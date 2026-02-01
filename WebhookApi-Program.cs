using Zeebe.Client;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Configure Zeebe client
var config = builder.Configuration;
var zeebeClient = CamundaCloudClientBuilder
    .Builder()
    .UseClientId(config["Camunda:ClientId"]!)
    .UseClientSecret(config["Camunda:ClientSecret"]!)
    .UseAuthServer(config["Camunda:AuthServerUrl"]!)
    .UseContactPoint(config["Camunda:ZeebeAddress"]!)
    .Build();

builder.Services.AddSingleton<IZeebeClient>(zeebeClient);

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

Console.WriteLine("========================================");
Console.WriteLine("🌐 Multi-Platform Webhook API");
Console.WriteLine("========================================");
Console.WriteLine("📍 Grist:    http://localhost:5000/webhook/grist");
Console.WriteLine("📍 Formaloo: http://localhost:5000/webhook/formaloo");
Console.WriteLine("📍 Health:   http://localhost:5000/webhook/health");
Console.WriteLine("📍 Swagger:  http://localhost:5000/swagger");
Console.WriteLine("========================================");
Console.WriteLine("✅ Server ready to receive webhooks!\n");

app.Run("http://localhost:5000");
