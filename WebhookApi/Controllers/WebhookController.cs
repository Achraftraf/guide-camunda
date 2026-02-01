using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Zeebe.Client;

[ApiController]
[Route("[controller]")]
public class WebhookController : ControllerBase
{
    private readonly IZeebeClient _client;
    private readonly IConfiguration _config;

    public WebhookController(IZeebeClient client, IConfiguration config)
    {
        _client = client;
        _config = config;
    }

    [HttpPost("grist")]
    public async Task<IActionResult> GristWebhook([FromBody] JsonElement rawPayload)
    {
        Console.WriteLine("\n GRIST webhook received (Raw):");
        Console.WriteLine(rawPayload.ToString());

        // Attempt to parse standard Grist webhook format (usually a list of records)
        // Example: [{ "id": 1, "fields": { "OrderId": "...", ... } }]
        
        string orderId = "UNKNOWN";
        string customerName = "UNKNOWN";
        decimal amount = 0;
        string gristRowId = "0";

        try 
        {
            if (rawPayload.ValueKind == JsonValueKind.Array)
            {
                var firstRecord = rawPayload[0]; // Take first item
                gristRowId = firstRecord.GetProperty("id").ToString();
                
                // Grist usually puts data in "fields" or directly if flattened
                if (firstRecord.TryGetProperty("fields", out var fields))
                {
                   orderId = fields.GetProperty("OrderId").GetString() ?? "";
                   customerName = fields.GetProperty("CustomerName").GetString() ?? "";
                   
                   var amountJson = fields.GetProperty("Amount");
                   amount = amountJson.ValueKind == JsonValueKind.Number ? amountJson.GetDecimal() : decimal.Parse(amountJson.GetString() ?? "0");
                }
                else
                {
                   // Fallback for flat structure
                   // Fallback for flat structure
                   
                   // Re-checking the structure based on log: [{"id":1, "OrderId":"...", ...}] which is FLAT inside the array.
                   // The previous logic used 'firstRecord' which is correct.
                   orderId = firstRecord.GetProperty("OrderId").GetString() ?? "";
                   customerName = firstRecord.GetProperty("CustomerName").GetString() ?? "";
                   
                   var amountJson = firstRecord.GetProperty("Amount");
                   amount = amountJson.ValueKind == JsonValueKind.Number ? amountJson.GetDecimal() : decimal.Parse(amountJson.GetString() ?? "0");
                }
            }
            else 
            {
                // Single object fallback
                gristRowId = rawPayload.TryGetProperty("id", out var idElem) ? idElem.ToString() : "0";
                orderId = rawPayload.GetProperty("OrderId").GetString() ?? "";
                customerName = rawPayload.GetProperty("CustomerName").GetString() ?? "";
                
                var amountJson = rawPayload.GetProperty("Amount");
                amount = amountJson.ValueKind == JsonValueKind.Number ? amountJson.GetDecimal() : decimal.Parse(amountJson.GetString() ?? "0");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Parsing Error: {ex.Message} - proceeding with partial data");
        }

        Console.WriteLine($"Extracted: {orderId} - {customerName} - Amount: {amount}");

        var variables = JsonSerializer.Serialize(new
        {
            platform = "grist",
            order_id = orderId,
            customer_name = customerName,
            amount = (double)amount,  // Explicitly cast to double for Camunda
            grist_row_id = gristRowId
        });

        Console.WriteLine($"\n [Zeebe] Sending CreateProcessInstanceCommand...");
        try
        {
            var response = await _client.NewCreateProcessInstanceCommand()
                .BpmnProcessId("order_process")
                .LatestVersion()
                .Variables(variables)
                .Send();

            Console.WriteLine($"\n Process started: {response.ProcessInstanceKey}");
            return Ok(new { success = true, instanceKey = response.ProcessInstanceKey });
        }
        catch (Exception ex)
        {
             Console.WriteLine($"\n [CRITICAL ERROR] Failed to start process on Zeebe: {ex.Message}");
             if (ex.InnerException != null) 
             {
                 Console.WriteLine($" Inner: {ex.InnerException.Message}");
             }
             return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpPost("formaloo")]
    public async Task<IActionResult> FormalooWebhook([FromBody] FormalooPayload payload)
    {
        Console.WriteLine("\n FORMALOO webhook received");
        Console.WriteLine($"Order: {payload.Data.OrderId} - {payload.Data.CustomerName}");

        var variables = JsonSerializer.Serialize(new
        {
            platform = "formaloo",
            order_id = payload.Data.OrderId,
            customer_name = payload.Data.CustomerName,
            amount = payload.Data.Amount,
            submission_id = payload.Id
        });

        Console.WriteLine($"\n [Zeebe] Sending CreateProcessInstanceCommand...");
        try 
        {
            var response = await _client.NewCreateProcessInstanceCommand()
                .BpmnProcessId("order_process")
                .LatestVersion()
                .Variables(variables)
                .Send();

            Console.WriteLine($"\n Process started: {response.ProcessInstanceKey}");
            return Ok(new { success = true, instanceKey = response.ProcessInstanceKey });
        }
        catch (Exception ex)
        {
             Console.WriteLine($"\n [CRITICAL ERROR] Failed to start process on Zeebe: {ex.Message}");
             return StatusCode(500, new { error = ex.Message });
        }
    }
}

public record GristPayload(
    int Id,
    string OrderId,
    string CustomerName,
    decimal Amount
);

public record FormalooPayload(
    string Id,
    FormalooData Data
);

public record FormalooData(
    string OrderId,
    string CustomerName,
    decimal Amount
);
