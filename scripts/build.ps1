# Compila la solución PDFStation en Debug o Release.
param([ValidateSet('Debug','Release')][string]$Configuration = 'Debug')

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet build 'src\PDFStation.App\PDFStation.App.csproj' -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "La compilación de la aplicación falló (código $LASTEXITCODE)." }
dotnet build 'tests\PDFStation.Tests\PDFStation.Tests.csproj' -c $Configuration
if ($LASTEXITCODE -ne 0) { throw "La compilación de las pruebas falló (código $LASTEXITCODE)." }
Write-Host "Compilación $Configuration correcta." -ForegroundColor Green
