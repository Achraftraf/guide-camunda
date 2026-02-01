using Microsoft.AspNetCore.Mvc;
using Zeebe.Client;

namespace WebhookApi.Controllers;

[ApiController]
[Route("[controller]")]
public class WebhookController : ControllerBase
{
    private readonly IZeebeClient _client;
    private readonly IConfiguration _config;
    private readonly ILogger<WebhookController> _logger;
    
    public WebhookController(
        IZeebeClient client, 
        IConfiguration config,
        ILogger<WebhookController> logger)
    {
        _client = client;
        _config = config;
        _logger = logger;
    }
    
    [HttpPost("grist")]
    public async Task<IActionResult> GristWebhook([FromBody] GristPayload payload)
    {
        _logger.LogInformation("========================================");
        _logger.LogInformation("📨 GRIST webhook received");
        _logger.LogInformation("========================================");
        _logger.LogInformation("Order ID: {OrderId}", payload.OrderId);
        _logger.LogInformation("Customer: {CustomerName}", payload.CustomerName);
        _logger.LogInformation("Amount: ${Amount}", payload.Amount);
        _logger.LogInformation("Row ID: {RowId}", payload.Id);
        
        try
        {
            _logger.LogInformation("🚀 Starting Camunda process...");
            
            var response = await _client.NewCreateProcessInstanceCommand()
                .BpmnProcessId("order_process")
                .LatestVersion()
                .Variables(new
                {
                    platform = "grist",
                    order_id = payload.OrderId,
                    customer_name = payload.CustomerName,
                    amount = payload.Amount,
                    grist_row_id = payload.Id.ToString()
                })
                .Send();
            
            _logger.LogInformation("✅ Process started successfully!");
            _logger.LogInformation("Instance Key: {InstanceKey}", response.ProcessInstanceKey);
            _logger.LogInformation("========================================\n");
            
            return Ok(new 
            { 
                success = true, 
                platform = "grist",
                processInstanceKey = response.ProcessInstanceKey 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error starting process");
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }
    
    [HttpPost("formaloo")]
    public async Task<IActionResult> FormalooWebhook([FromBody] FormalooPayload payload)
    {
        _logger.LogInformation("========================================");
        _logger.LogInformation("📨 FORMALOO webhook received");
        _logger.LogInformation("========================================");
        _logger.LogInformation("Order ID: {OrderId}", payload.Data.OrderId);
        _logger.LogInformation("Customer: {CustomerName}", payload.Data.CustomerName);
        _logger.LogInformation("Amount: ${Amount}", payload.Data.Amount);
        _logger.LogInformation("Submission ID: {SubmissionId}", payload.Id);
        
        try
        {
            _logger.LogInformation("🚀 Starting Camunda process...");
            
            var response = await _client.NewCreateProcessInstanceCommand()
                .BpmnProcessId("order_process")
                .LatestVersion()
                .Variables(new
                {
                    platform = "formaloo",
                    order_id = payload.Data.OrderId,
                    customer_name = payload.Data.CustomerName,
                    amount = payload.Data.Amount,
                    submission_id = payload.Id
                })
                .Send();
            
            _logger.LogInformation("✅ Process started successfully!");
            _logger.LogInformation("Instance Key: {InstanceKey}", response.ProcessInstanceKey);
            _logger.LogInformation("========================================\n");
            
            return Ok(new 
            { 
                success = true, 
                platform = "formaloo",
                processInstanceKey = response.ProcessInstanceKey 
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error starting process");
            return StatusCode(500, new { success = false, error = ex.Message });
        }
    }
    
    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new 
        { 
            status = "healthy",
            timestamp = DateTime.UtcNow,
            endpoints = new
            {
                grist = "/webhook/grist",
                formaloo = "/webhook/formaloo"
            }
        });
    }
}

// DTOs (Data Transfer Objects)
public record GristPayload(
    int Id,
    string OrderId,
    string CustomerName,
    decimal Amount,
    string? Status = null
);

public record FormalooPayload(
    string Id,
    FormalooData Data
);

public record FormalooData(
    string OrderId,
    string CustomerName,
    decimal Amount,
    string? Status = null
);
