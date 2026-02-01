# Force clean rebuild and restart
Write-Host "Stopping all .NET processes..." -ForegroundColor Yellow
Get-Process -Name "dotnet" -ErrorAction SilentlyContinue | Stop-Process -Force

Write-Host "Cleaning builds..." -ForegroundColor Yellow
dotnet clean WebhookApi\WebhookApi.csproj
dotnet clean OrderWorker\OrderWorker.csproj

Write-Host "Rebuilding..." -ForegroundColor Yellow
dotnet build WebhookApi\WebhookApi.csproj
dotnet build OrderWorker\OrderWorker.csproj

Write-Host "`nStarting services..." -ForegroundColor Green

# Start OrderWorker
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd OrderWorker; dotnet run"

# Start WebhookApi
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd WebhookApi; dotnet run"

# Start ngrok
if (Get-Command ngrok -ErrorAction SilentlyContinue) {
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "ngrok http --url=karrie-zodiacal-equatorially.ngrok-free.dev 5000"
}

Write-Host "`nAll services restarted with clean build!" -ForegroundColor Green
Read-Host -Prompt "Press Enter to exit"
