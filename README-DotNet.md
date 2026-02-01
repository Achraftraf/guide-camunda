# Camunda 8 + Grist + Formaloo with .NET C#

Complete workflow automation using .NET 8, C#, and Camunda 8 Cloud. Integrates with both Grist spreadsheets and Formaloo forms.

## 🎯 What You Get

Two integrated workflow systems:
1. **Grist Flow**: Spreadsheet rows → Camunda workflow → Auto-update status
2. **Formaloo Flow**: Form submissions → Camunda workflow → Auto-update status

Both use the **same** BPMN process and .NET worker!

## 📋 Prerequisites

- **.NET 8 SDK** - Download from https://dotnet.microsoft.com/download
- **Visual Studio 2022** or **VS Code** or **Rider**
- **Camunda Cloud account** - https://signup.camunda.com/
- **Grist account** - https://www.getgrist.com/
- **Formaloo account** - https://www.formaloo.com/
- **ngrok** (for testing) - https://ngrok.com/

## 🚀 Quick Start

### 1. Create Projects

```bash
# Create solution
mkdir CamundaIntegration
cd CamundaIntegration

# Create worker project
dotnet new console -n OrderWorker
cd OrderWorker
dotnet add package Zeebe.Client
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Json
cd ..

# Create API project
dotnet new webapi -n WebhookApi
cd WebhookApi
dotnet add package Zeebe.Client
cd ..

# Create solution file
dotnet new sln
dotnet sln add OrderWorker/OrderWorker.csproj
dotnet sln add WebhookApi/WebhookApi.csproj
```

### 2. Copy Code Files

Copy the provided files to your project:

**OrderWorker project:**
- `OrderWorker-Program.cs` → `OrderWorker/Program.cs`
- `OrderWorker.csproj` → `OrderWorker/OrderWorker.csproj`
- `appsettings.json` → `OrderWorker/appsettings.json`

**WebhookApi project:**
- `WebhookApi-Program.cs` → `WebhookApi/Program.cs`
- `WebhookController.cs` → `WebhookApi/Controllers/WebhookController.cs`
- `WebhookApi.csproj` → `WebhookApi/WebhookApi.csproj`
- `appsettings.json` → `WebhookApi/appsettings.json`

### 3. Configure Settings

Edit `appsettings.json` in both projects with your actual credentials:

```json
{
  "Camunda": {
    "ZeebeAddress": "your-cluster.zeebe.camunda.io:443",
    "ClientId": "your_client_id",
    "ClientSecret": "your_secret",
    "AuthServerUrl": "your_auth_url"
  },
  "Grist": {
    "ApiKey": "your_grist_key",
    "DocId": "your_doc_id"
  },
  "Formaloo": {
    "ApiKey": "your_formaloo_key",
    "FormSlug": "your-form-slug"
  }
}
```

### 4. Run the Applications

**Terminal 1 - Worker:**
```bash
cd OrderWorker
dotnet run
```

**Terminal 2 - Webhook API:**
```bash
cd WebhookApi
dotnet run
```

**Terminal 3 - ngrok:**
```bash
ngrok http 5000
```

Copy the ngrok HTTPS URL for webhook configuration.

### 5. Configure Webhooks

**Grist:**
1. Open your Grist document
2. Three dots (⋮) → Document Settings → Webhooks
3. Add webhook: `https://your-ngrok-url.ngrok.io/webhook/grist`
4. Table: Orders, Events: Add + Update

**Formaloo:**
1. Open your form → Settings → Webhooks
2. Add webhook: `https://your-ngrok-url.ngrok.io/webhook/formaloo`
3. Event: On Submit

### 6. Test!

**Test Grist:**
- Add a row to your Orders table
- Watch the status change from PENDING → APPROVED ✅

**Test Formaloo:**
- Submit your form
- Check submissions - status updates to APPROVED ✅

## 📁 Project Structure

```
CamundaIntegration/
├── CamundaIntegration.sln
├── OrderWorker/
│   ├── Program.cs                  # Worker that processes jobs
│   ├── OrderWorker.csproj
│   ├── appsettings.json           # Configuration
│   └── bin/
└── WebhookApi/
    ├── Program.cs                  # API startup
    ├── WebhookApi.csproj
    ├── appsettings.json           # Configuration
    └── Controllers/
        └── WebhookController.cs    # Webhook endpoints
```

## 🔧 Development

### Build Solution
```bash
dotnet build
```

### Run Tests (add tests later)
```bash
dotnet test
```

### Publish for Production
```bash
# Worker
cd OrderWorker
dotnet publish -c Release -o ./publish

# API
cd ../WebhookApi
dotnet publish -c Release -o ./publish
```

## 🎛️ Features

- ✅ **Async/Await** - Non-blocking I/O operations
- ✅ **Type Safety** - C# strong typing prevents errors
- ✅ **Dependency Injection** - Clean architecture
- ✅ **Configuration Management** - appsettings.json
- ✅ **Logging** - Built-in ILogger
- ✅ **Swagger UI** - API documentation at /swagger
- ✅ **Health Checks** - GET /webhook/health
- ✅ **Cross-Platform** - Runs on Windows, Linux, macOS

## 🐛 Troubleshooting

**Worker won't connect?**
```bash
# Check configuration
cat appsettings.json

# Verify .NET version
dotnet --version

# Check Camunda cluster status
# Go to console.camunda.io
```

**NuGet restore fails?**
```bash
dotnet restore
dotnet clean
dotnet build
```

**Webhook returns 404?**
```bash
# Verify routes in WebhookController.cs
# Check API is running on port 5000
# Test with: curl http://localhost:5000/webhook/health
```

**SSL/TLS errors?**
```bash
# Update .NET SDK
dotnet --version  # Should be 8.0 or higher

# Verify Zeebe address uses https://
```

## 🚀 Production Deployment

### Azure App Service

```bash
# Publish
dotnet publish -c Release

# Deploy to Azure (install Azure CLI first)
az webapp up --name your-app-name --resource-group your-rg
```

### Docker

Create `Dockerfile`:

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 5000

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WebhookApi/WebhookApi.csproj", "WebhookApi/"]
RUN dotnet restore "WebhookApi/WebhookApi.csproj"
COPY . .
WORKDIR "/src/WebhookApi"
RUN dotnet build "WebhookApi.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "WebhookApi.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "WebhookApi.dll"]
```

Build and run:
```bash
docker build -t camunda-webhook-api .
docker run -p 5000:5000 camunda-webhook-api
```

### Windows Service

Install as Windows Service:

```bash
# Publish as self-contained
dotnet publish -c Release -r win-x64 --self-contained

# Install service
sc create CamundaWorker binPath="C:\path\to\OrderWorker.exe"
sc start CamundaWorker
```

## 📚 Resources

- **Zeebe Client .NET**: https://github.com/camunda-community-hub/zeebe-client-csharp
- **Camunda Docs**: https://docs.camunda.io/
- **Grist API**: https://support.getgrist.com/api/
- **Formaloo API**: https://docs.formaloo.com/
- **.NET Documentation**: https://learn.microsoft.com/dotnet/

## 🎓 What You've Learned

- ✅ Building Zeebe workers with .NET
- ✅ Creating webhook APIs with ASP.NET Core
- ✅ Async programming in C#
- ✅ Configuration management
- ✅ HTTP client usage
- ✅ Integration with third-party APIs
- ✅ BPMN workflow design
- ✅ Event-driven architecture

## 🤝 Contributing

Feel free to submit issues and enhancement requests!

## 📄 License

MIT License - feel free to use this code in your projects!
