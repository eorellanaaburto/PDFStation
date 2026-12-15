# Elimina carpetas de compilación generadas (bin/obj). No toca los archivos de código ni los documentos.
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
Get-ChildItem -Recurse -Directory -Include bin,obj | Where-Object { $_.FullName -notmatch '\\\.git\\' } |
    ForEach-Object { Remove-Item $_.FullName -Recurse -Force }
Write-Host "Limpieza completada." -ForegroundColor Green
