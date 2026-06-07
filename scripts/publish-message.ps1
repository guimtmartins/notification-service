# Usage:
#   .\scripts\publish-message.ps1                        # Email (default)
#   .\scripts\publish-message.ps1 -Channel Email
#   .\scripts\publish-message.ps1 -Channel Webhook -Recipient "https://webhook.site/your-id"

param(
    [ValidateSet("Email", "Webhook")]
    [string]$Channel = "Email",

    [string]$Recipient = "test@example.com",
    [string]$Subject   = "Hello from Notification Service",
    [string]$Body      = "This is a test notification sent at $(Get-Date -Format 'HH:mm:ss')"
)

$channelValue = if ($Channel -eq "Email") { 0 } else { 1 }

$payload = @{
    NotificationId = [guid]::NewGuid().ToString()
    Recipient      = $Recipient
    Subject        = $Subject
    Body           = $Body
    Channel        = $channelValue
    OccurredAt     = (Get-Date).ToUniversalTime().ToString("o")
} | ConvertTo-Json -Compress

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$tmpFile = "$env:TEMP\notification-msg.json"
[System.IO.File]::WriteAllText($tmpFile, $payload, $utf8NoBom)

Write-Host ""
Write-Host "Sending $Channel notification..." -ForegroundColor Cyan
Write-Host "Recipient : $Recipient"
Write-Host "Subject   : $Subject"
Write-Host ""

$result = aws --endpoint-url=http://localhost:4566 --region us-east-1 sqs send-message `
    --queue-url http://localhost:4566/000000000000/notifications `
    --message-body "file://$tmpFile" | ConvertFrom-Json

if ($result.MessageId) {
    Write-Host "Message sent!" -ForegroundColor Green
    Write-Host "MessageId : $($result.MessageId)"
    if ($Channel -eq "Email") {
        Write-Host ""
        Write-Host "Check inbox at: http://localhost:8025" -ForegroundColor Yellow
    }
} else {
    Write-Host "Failed to send message." -ForegroundColor Red
}
