# publish-self-contained.ps1
# اجرای این اسکریپت همه‌ی پروژه‌ها را به صورت self-contained (با runtime داخلی) منتشر می‌کند.
# خروجی: .\publish\api ، .\publish\webapp ، .\publish\backoffice
# سپس می‌توانید پوشهٔ publish\api را با FTP روی هاست آپلود کنید (نیازی به نصب .NET روی هاست نیست).

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64",
    [string]$OutputRoot = ".\publish",
    [string]$Projects = "api,webapp,backoffice"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host "=== آماده‌سازی پوشهٔ خروجی ===" -ForegroundColor Cyan
New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null

$projectMap = @{
    api = "Presentations/Api/Api.csproj"
    webapp = "Presentations/WebApp/WebApp.csproj"
    backoffice = "Presentations/BackOffice/BackOffice.csproj"
}
$selectedProjects = @($Projects -split ',' | ForEach-Object { $_.Trim().ToLowerInvariant() } | Where-Object { $_ } | Select-Object -Unique)
if ($selectedProjects.Count -eq 0) { throw "Projects cannot be empty. Use api,webapp,backoffice." }
foreach ($project in $selectedProjects) {
    if (-not $projectMap.ContainsKey($project)) { throw "Unknown project '$project'. Allowed: api,webapp,backoffice." }
    $projectOutput = Join-Path $OutputRoot $project
    if (Test-Path $projectOutput) { Remove-Item -LiteralPath $projectOutput -Recurse -Force }
    New-Item -ItemType Directory -Force -Path $projectOutput | Out-Null

    Write-Host "=== انتشار $project ===" -ForegroundColor Cyan
    if ($project -eq "api") {
        dotnet publish $projectMap[$project] -c $Configuration -r $Runtime --self-contained true -o $projectOutput
    }
    else {
        dotnet publish $projectMap[$project] -c $Configuration -o $projectOutput
    }
    if ($LASTEXITCODE -ne 0) { throw "$project publish failed" }
}

Write-Host ""
Write-Host "=== انجام شد ===" -ForegroundColor Green
foreach ($project in $selectedProjects) { Write-Host "$project`: $OutputRoot/$project" }
Write-Host ""
Write-Host "نکته: فایل appsettings.Production.json را به صورت دستی در $OutputRoot/api بگذارید (نمونه در docs/DEPLOYMENT.md)."
