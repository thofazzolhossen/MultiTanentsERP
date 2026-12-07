[CmdletBinding()]
param(
    [string]$SonarHostUrl = $(if ($env:SONAR_HOST_URL) { $env:SONAR_HOST_URL } else { "http://localhost:9000" }),
    [string]$ProjectKey = "MultiTERP",
    [string]$ProjectName = "MultiTERP",
    [string]$Configuration = "Release",
    [string]$Token = $env:SONAR_TOKEN
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($Token)) {
    throw "SONAR_TOKEN is not set. Create a token in SonarQube (My Account > Security), then run: `$env:SONAR_TOKEN = '<token>'"
}

$root = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$solution = Join-Path $root "MultiTERP.sln"
$runSettings = Join-Path $root "tests\coverlet.runsettings"
$results = Join-Path $root "artifacts\coverage"
$coverageGlob = "artifacts/coverage/**/coverage.opencover.xml"

if (-not (Test-Path $solution)) {
    throw "Solution not found: $solution"
}

if (-not (Get-Command dotnet-sonarscanner -ErrorAction SilentlyContinue)) {
    Write-Host "Installing dotnet-sonarscanner..."
    dotnet tool install --global dotnet-sonarscanner
}

if (Test-Path $results) {
    Remove-Item -Path $results -Recurse -Force
}

Push-Location $root
try {
    & dotnet sonarscanner begin `
        "/k:$ProjectKey" `
        "/n:$ProjectName" `
        "/d:sonar.host.url=$SonarHostUrl" `
        "/d:sonar.token=$Token" `
        "/d:sonar.cs.opencover.reportsPaths=$coverageGlob"
    if ($LASTEXITCODE -ne 0) { throw "dotnet sonarscanner begin failed." }

    & dotnet build $solution -c $Configuration --no-incremental
    if ($LASTEXITCODE -ne 0) { throw "dotnet build failed." }

    & dotnet test $solution -c $Configuration --no-build --settings $runSettings --results-directory $results
    if ($LASTEXITCODE -ne 0) { throw "dotnet test failed." }

    & dotnet sonarscanner end "/d:sonar.token=$Token"
    if ($LASTEXITCODE -ne 0) { throw "dotnet sonarscanner end failed." }

    Write-Host "Analysis uploaded to $SonarHostUrl (project: $ProjectKey)."
}
finally {
    Pop-Location
}
