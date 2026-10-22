# publish-self-contained.ps1
# اجرای این اسکریپت همه‌ی پروژه‌ها را به صورت self-contained (با runtime داخلی) منتشر می‌کند.
# خروجی: .\publish\api ، .\publish\webapp ، .\publish\backoffice
# سپس می‌توانید پوشهٔ publish\api را با FTP روی هاست آپلود کنید (نیازی به نصب .NET روی هاست نیست).

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$OutputRoot = ".\publish"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "=== پاک‌سازی پوشهٔ خروجی ===" -ForegroundColor Cyan
if (Test-Path $OutputRoot) { Remove-Item -Recurse -Force $OutputRoot }
New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null

Write-Host "=== انتشار Api (self-contained, $Runtime) ===" -ForegroundColor Cyan
dotnet publish Presentations/Api/Api.csproj -c $Configuration -r $Runtime --self-contained true -o "$OutputRoot/api"
if ($LASTEXITCODE -ne 0) { throw "Api publish failed" }

Write-Host "=== انتشار WebApp (Blazor WASM) ===" -ForegroundColor Cyan
dotnet publish Presentations/WebApp/WebApp.csproj -c $Configuration -o "$OutputRoot/webapp"
if ($LASTEXITCODE -ne 0) { throw "WebApp publish failed" }

Write-Host "=== انتشار BackOffice (Blazor WASM) ===" -ForegroundColor Cyan
dotnet publish Presentations/BackOffice/BackOffice.csproj -c $Configuration -o "$OutputRoot/backoffice"
if ($LASTEXITCODE -ne 0) { throw "BackOffice publish failed" }

Write-Host ""
Write-Host "=== انجام شد ===" -ForegroundColor Green
Write-Host "Api:      $OutputRoot/api"
Write-Host "WebApp:   $OutputRoot/webapp"
Write-Host "BackOffice: $OutputRoot/backoffice"
Write-Host ""
Write-Host "نکته: فایل appsettings.Production.json را به صورت دستی در $OutputRoot/api بگذارید (نمونه در docs/DEPLOYMENT.md)."
