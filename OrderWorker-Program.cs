using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Zeebe.Client;
using Zeebe.Client.Api.Responses;
using Zeebe.Client.Api.Worker;

class Program
{
    private static IConfiguration? _config;
    private static readonly HttpClient _httpClient = new HttpClient();
    
    static async Task Main(string[] args)
    {
        // Load configuration
        _config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
        
        Console.WriteLine("========================================");
        Console.WriteLine("🚀 .NET Zeebe Worker Starting...");
        Console.WriteLine("========================================");
        
        // Create Zeebe client
        var client = CreateZeebeClient();
        
        // Create worker
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset);
        
        client.NewWorker()
            .JobType("process-order")
            .Handler(HandleJob)
            .MaxJobsActive(5)
            .Name("dotnet-order-worker")
            .AutoCompletion()
            .PollInterval(TimeSpan.FromSeconds(1))
            .PollingTimeout(TimeSpan.FromSeconds(10))
            .Open();
        
        Console.WriteLine("✅ Worker ready! Listening for jobs...");
        Console.WriteLine("📊 Grist: " + (_config["Grist:ApiKey"] != null ? "✅" : "❌"));
        Console.WriteLine("📝 Formaloo: " + (_config["Formaloo:ApiKey"] != null ? "✅" : "❌"));
        Console.WriteLine("========================================");
        Console.WriteLine("Press Ctrl+C to exit\n");
        
        // Keep running
        Console.CancelKeyPress += (sender, e) => {
            e.Cancel = true;
            signal.Set();
        };
        
        signal.WaitOne();
        
        Console.WriteLine("\n👋 Shutting down worker...");
    }
    
    private static IZeebeClient CreateZeebeClient()
    {
        var address = _config!["Camunda:ZeebeAddress"];
        var clientId = _config["Camunda:ClientId"];
        var clientSecret = _config["Camunda:ClientSecret"];
        var authServer = _config["Camunda:AuthServerUrl"];
        
        return CamundaCloudClientBuilder
            .Builder()
            .UseClientId(clientId!)
            .UseClientSecret(clientSecret!)
            .UseAuthServer(authServer!)
            .UseContactPoint(address!)
            .Build();
    }
    
    private static async Task HandleJob(IJobClient jobClient, IJob job)
    {
        Console.WriteLine($"\n📥 Job received: {job.Key}");
        
        var variables = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            job.Variables
        );
        
        if (variables == null)
        {
            Console.WriteLine("❌ Failed to parse job variables");
            return;
        }
        
        var platform = variables["platform"].GetString();
        var orderId = variables["order_id"].GetString();
        var customerName = variables["customer_name"].GetString();
        var amount = variables["amount"].GetDecimal();
        
        Console.WriteLine($"💼 Processing {platform?.ToUpper()} order:");
        Console.WriteLine($"   Order ID: {orderId}");
        Console.WriteLine($"   Customer: {customerName}");
        Console.WriteLine($"   Amount: ${amount}");
        
        // Simulate processing
        Console.WriteLine("⏳ Processing...");
        await Task.Delay(2000);
        
        try
        {
            if (platform == "grist")
            {
                await UpdateGrist(variables);
            }
            else if (platform == "formaloo")
            {
                await UpdateFormaloo(variables);
            }
            
            Console.WriteLine($"✅ {platform?.ToUpper()} updated successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Error: {ex.Message}");
            throw;
        }
    }
    
    private static async Task UpdateGrist(Dictionary<string, JsonElement> vars)
    {
        var apiKey = _config!["Grist:ApiKey"];
        var docId = _config["Grist:DocId"];
        var rowId = vars["grist_row_id"].GetString();
        
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(docId))
        {
            throw new InvalidOperationException("Grist configuration missing");
        }
        
        var url = $"https://docs.getgrist.com/api/docs/{docId}/tables/Orders/records";
        
        var payload = new
        {
            records = new[]
            {
                new
                {
                    id = int.Parse(rowId!),
                    fields = new { status = "APPROVED" }
                }
            }
        };
        
        var request = new HttpRequestMessage(HttpMethod.Patch, url);
        request.Headers.Add("Authorization", $"Bearer {apiKey}");
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json"
        );
        
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        
        Console.WriteLine("📊 Grist row updated");
    }
    
    private static async Task UpdateFormaloo(Dictionary<string, JsonElement> vars)
    {
        var apiKey = _config!["Formaloo:ApiKey"];
        var formSlug = _config["Formaloo:FormSlug"];
        var submissionId = vars["submission_id"].GetString();
        
        if (string.IsNullOrEmpty(apiKey) || string.IsNullOrEmpty(formSlug))
        {
            throw new InvalidOperationException("Formaloo configuration missing");
        }
        
        var url = $"https://api.formaloo.me/v3.0/forms/{formSlug}/rows/{submissionId}/";
        
        var payload = new { data = new { status = "APPROVED" } };
        
        var request = new HttpRequestMessage(HttpMethod.Patch, url);
        request.Headers.Add("x-api-key", apiKey);
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json"
        );
        
        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
        
        Console.WriteLine("📝 Formaloo submission updated");
    }
}
