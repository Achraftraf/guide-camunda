using System;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using Zeebe.Client;
using Zeebe.Client.Api.Responses;
using Zeebe.Client.Api.Worker;

class Program
{
    private static List<IJobWorker> _workers = new List<IJobWorker>();
    private static IConfiguration _config = null!;
    private static HttpClient _httpClient = new HttpClient();

    static async Task Main(string[] args)
    {
        // Load configuration
        _config = new ConfigurationBuilder()
            .SetBasePath(AppDomain.CurrentDomain.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        Console.WriteLine("========================================");
        Console.WriteLine("\n .NET Zeebe Worker Starting...");
        Console.WriteLine("========================================");

        try 
        {
            // Create Zeebe client
            var client = CreateZeebeClient();

            // Check connection
            Console.WriteLine(" Checking connection to Zeebe...");
            var topology = client.TopologyRequest().Send().GetAwaiter().GetResult();
            Console.WriteLine($" Connected to Zeebe! Cluster contains {topology.Brokers.Count} brokers.");
            Console.WriteLine($" Zeebe Gateway: {topology.GatewayVersion}");

            // Start worker
            using var signal = new EventWaitHandle(false, EventResetMode.AutoReset);

            var worker = client.NewWorker()
                .JobType("process-order")
                .Handler(HandleJob)
                .MaxJobsActive(10)
                .Name("order-worker-main")
                .Timeout(TimeSpan.FromSeconds(30))
                .PollInterval(TimeSpan.FromMilliseconds(500)) // Poll every 500ms
                .PollingTimeout(TimeSpan.FromSeconds(10))
                .AutoCompletion()
                .Open();

            Console.WriteLine("\n ✓ Worker registered successfully!");
            Console.WriteLine(" Listening for job type: 'process-order'");
            Console.WriteLine(" Worker name: order-worker-main");
            
            // Register second worker for send-message
            var sendMessageWorker = client.NewWorker()
                .JobType("send-message")
                .Handler(HandleSendMessage)
                .MaxJobsActive(5)
                .Name("send-message-worker")
                .Timeout(TimeSpan.FromSeconds(30))
                .PollInterval(TimeSpan.FromSeconds(1))
                .PollingTimeout(TimeSpan.FromSeconds(10))
                .Open();
                
            Console.WriteLine(" ✓ Send Message Worker registered!");
            Console.WriteLine(" Listening for job type: 'send-message'");
            Console.WriteLine("========================================\n");

            // Heartbeat loop
            _ = Task.Run(async () => {
                while(true) {
                    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Polling Zeebe for jobs...");
                    await Task.Delay(10000);
                }
            });

            // Keep running
            Console.CancelKeyPress += (sender, e) => { e.Cancel = true; signal.Set(); };
            signal.WaitOne();
        }
        catch (Exception ex)
        {
            Console.WriteLine("\n[CRITICAL ERROR] Worker failed to start:");
            Console.WriteLine(ex.Message);
            if (ex.InnerException != null) Console.WriteLine($"Inner: {ex.InnerException.Message}");
            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }

    private static IZeebeClient CreateZeebeClient()
    {
        var address = _config["Camunda:ZeebeAddress"];
        var clientId = _config["Camunda:ClientId"];
        var clientSecret = _config["Camunda:ClientSecret"];
        var authServer = _config["Camunda:AuthServerUrl"];

        // Remove protocol if present
        var cleanAddress = address.Replace("https://", "").Replace("http://", "");

        return ZeebeClient.Builder()
            .UseGatewayAddress(cleanAddress)
            .UseTransportEncryption()
            .UseAccessTokenSupplier(new SimpleCamundaTokenProvider(
                authServer,
                clientId,
                clientSecret
            ))
            .Build();
    }

    private static async Task HandleJob(IJobClient jobClient, IJob job)
    {
        Console.WriteLine($"\n [{DateTime.Now:HH:mm:ss}] Job Claimed: {job.Key}");
        Console.WriteLine($" [Debug] Raw Variables: {job.Variables}");

        try 
        {
            var variables = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(job.Variables);
            
            if (variables == null || !variables.ContainsKey("platform"))
            {
                Console.WriteLine(" [ERROR] Job is missing 'platform' variable. Cannot proceed.");
                return;
            }

            var platform = variables["platform"].GetString();
            var orderId = variables.ContainsKey("order_id") ? variables["order_id"].GetString() : "N/A";
            var customerName = variables.ContainsKey("customer_name") ? variables["customer_name"].GetString() : "N/A";
            
            // Handle amount which might be string or number
            decimal amount = 0;
            if (variables.TryGetValue("amount", out var amountElem))
            {
                amount = amountElem.ValueKind == JsonValueKind.Number ? amountElem.GetDecimal() : decimal.Parse(amountElem.GetString() ?? "0");
            }

            Console.WriteLine($"\n Processing {platform?.ToUpper()} order:");
            Console.WriteLine($" Order ID: {orderId}");
            Console.WriteLine($" Customer: {customerName}");
            Console.WriteLine($" Amount: ${amount}");

            // Simulate processing
            Console.WriteLine("\n Processing...");
            await Task.Delay(2000);

            if (platform == "grist")
            {
                await UpdateGrist(variables);
            }
            else if (platform == "formaloo")
            {
                await UpdateFormaloo(variables);
            }

            Console.WriteLine($"\n {platform?.ToUpper()} updated successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n [CRITICAL ERROR] Error processing job: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            throw; // Let it retry or fail in Zeebe
        }
    }

    private static async Task UpdateGrist(Dictionary<string, JsonElement> vars)
    {
        var apiKey = _config["Grist:ApiKey"];
        var docId = _config["Grist:DocId"];
        var rowId = vars["grist_row_id"].GetString();

        var url = $"https://docs.getgrist.com/api/docs/{docId}/tables/Orders/records";
        var payload = new { records = new[] { new { id = int.Parse(rowId), fields = new { status = "APPROVED" } } } };

        var request = new HttpRequestMessage(HttpMethod.Patch, url);
        request.Headers.Add("Authorization", $"Bearer {apiKey}");
        request.Content = new StringContent(
            JsonSerializer.Serialize(payload),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    private static async Task UpdateFormaloo(Dictionary<string, JsonElement> vars)
    {
        var apiKey = _config["Formaloo:ApiKey"];
        var formSlug = _config["Formaloo:FormSlug"];
        var submissionId = vars["submission_id"].GetString();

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
    }
}
