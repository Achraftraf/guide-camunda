#!/bin/bash

# Setup script for Camunda + Grist + Formaloo .NET Integration

echo "========================================"
echo "Camunda Integration Setup - .NET"
echo "========================================"
echo ""

# Check .NET installation
echo "Checking .NET installation..."
if ! command -v dotnet &> /dev/null; then
    echo "❌ ERROR: .NET 8 SDK not found!"
    echo "Please download from: https://dotnet.microsoft.com/download"
    exit 1
fi

echo "✅ .NET SDK found!"
dotnet --version
echo ""

# Create solution directory
echo "Creating solution structure..."
mkdir -p CamundaIntegration
cd CamundaIntegration

# Create Worker project
echo ""
echo "Creating OrderWorker project..."
dotnet new console -n OrderWorker --force
cd OrderWorker

echo "Installing NuGet packages for Worker..."
dotnet add package Zeebe.Client
dotnet add package Microsoft.Extensions.Configuration
dotnet add package Microsoft.Extensions.Configuration.Json
dotnet add package Microsoft.Extensions.Configuration.EnvironmentVariables

cd ..

# Create API project
echo ""
echo "Creating WebhookApi project..."
dotnet new webapi -n WebhookApi --force
cd WebhookApi

echo "Installing NuGet packages for API..."
dotnet add package Zeebe.Client
dotnet add package Swashbuckle.AspNetCore

# Create Controllers directory
mkdir -p Controllers

cd ..

# Create solution
echo ""
echo "Creating solution file..."
dotnet new sln --force
dotnet sln add OrderWorker/OrderWorker.csproj
dotnet sln add WebhookApi/WebhookApi.csproj

echo ""
echo "========================================"
echo "✅ Setup Complete!"
echo "========================================"
echo ""
echo "Next steps:"
echo "1. Copy the provided code files to the projects"
echo "2. Update appsettings.json with your credentials"
echo "3. Run: cd OrderWorker && dotnet run"
echo "4. Run: cd WebhookApi && dotnet run"
echo ""
echo "See README-DotNet.md for detailed instructions"
echo "========================================"
