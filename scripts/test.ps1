# Ejecuta las pruebas automatizadas y muestra el resumen.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
dotnet test 'tests\PDFStation.Tests\PDFStation.Tests.csproj' --logger 'console;verbosity=normal'
if ($LASTEXITCODE -ne 0) { throw "Hay pruebas que fallan (código $LASTEXITCODE)." }
