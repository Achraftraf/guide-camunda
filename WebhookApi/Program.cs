using Zeebe.Client;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add Zeebe client
var config = builder.Configuration;
var zeebeAddress = config["Camunda:ZeebeAddress"]!.Replace("https://", "").Replace("http://", "");
var authServer = config["Camunda:AuthServerUrl"];
var clientId = config["Camunda:ClientId"];
var clientSecret = config["Camunda:ClientSecret"];

var zeebeClient = ZeebeClient.Builder()
    .UseGatewayAddress(zeebeAddress)
    .UseTransportEncryption()
    .UseAccessTokenSupplier(new SimpleCamundaTokenProvider(
        authServer,
        clientId,
        clientSecret,
        "zeebe.camunda.io" // Standard audience for Camunda Cloud
    ))
    .Build();

builder.Services.AddSingleton(zeebeClient);

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

Console.WriteLine("\n Webhook API running on port 5000");
app.Run("http://localhost:5000");
