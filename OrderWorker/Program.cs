using System;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Zeebe.Client;
using Zeebe.Client.Api.Responses;
using Zeebe.Client.Api.Worker;

class Program
{
    private static IConfiguration _config = null!;
    private static HttpClient _httpClient = new HttpClient();

    static void Main(string[] args)
    {
        // Load configuration
        _config = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .Build();

        Console.WriteLine("========================================");
        Console.WriteLine("\n .NET Zeebe Worker Starting...");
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

        Console.WriteLine("\n Worker ready! Listening for jobs...");
        Console.WriteLine("Press Ctrl+C to exit");
        Console.WriteLine("========================================\n");

        // Keep running
        Console.CancelKeyPress += (sender, e) => { e.Cancel = true; signal.Set(); };
        signal.WaitOne();
    }

    private static IZeebeClient CreateZeebeClient()
    {
        var address = _config["Camunda:ZeebeAddress"];
        var clientId = _config["Camunda:ClientId"];
        var clientSecret = _config["Camunda:ClientSecret"];
        var authServer = _config["Camunda:AuthServerUrl"];

        // Remove protocol if present
        address = address.Replace("https://", "").Replace("http://", "");

        return ZeebeClient.Builder()
            .UseGatewayAddress(address)
            .UseTransportEncryption()
            .UseAccessTokenSupplier(new SimpleCamundaTokenProvider(
                authServer,
                clientId,
                clientSecret,
                "zeebe.camunda.io"
            ))
            .Build();
    }

    private static async Task HandleJob(IJobClient jobClient, IJob job)
    {
        Console.WriteLine($"\n Job received: {job.Key}");

        var variables = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(job.Variables);
        var platform = variables["platform"].GetString();
        var orderId = variables["order_id"].GetString();
        var customerName = variables["customer_name"].GetString();
        var amount = variables["amount"].GetDecimal();

        Console.WriteLine($"n Processing {platform.ToUpper()} order:");
        Console.WriteLine($" Order ID: {orderId}");
        Console.WriteLine($" Customer: {customerName}");
        Console.WriteLine($" Amount: ${amount}");

        // Simulate processing
        Console.WriteLine("n Processing...");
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

            Console.WriteLine($"n {platform.ToUpper()} updated successfully!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"n Error: {ex.Message}");
            throw;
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
