# Builds the Release version of the service into artifacts\publish.
$ErrorActionPreference = 'Stop'

$root = Split-Path $PSScriptRoot -Parent
$output = Join-Path $root 'artifacts\publish'

if (Test-Path $output) { Remove-Item $output -Recurse -Force }

dotnet publish (Join-Path $root 'ComputerDiagnostics.Worker') -c Release -r win-x64 --self-contained false -o $output
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE." }
