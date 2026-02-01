# Start OrderWorker
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd OrderWorker; dotnet run"

# Start WebhookApi
Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd WebhookApi; dotnet run"

# Check for ngrok
if (Get-Command ngrok -ErrorAction SilentlyContinue) {
    Start-Process powershell -ArgumentList "-NoExit", "-Command", "ngrok http --url=karrie-zodiacal-equatorially.ngrok-free.dev 5000"
}
else {
    Write-Host "Warning: ngrok not found in PATH. Skipping ngrok start." -ForegroundColor Yellow
}

Write-Host "All services started in separate windows."
Read-Host -Prompt "Press Enter to exit this launcher"
