#Requires -RunAsAdministrator
# Removes the service and its program files. Logs in %ProgramData%\ComputerDiagnostics are kept.
$ErrorActionPreference = 'Stop'

$name = 'ComputerDiagnostics'
$target = Join-Path $env:ProgramFiles $name

if (Get-Service $name -ErrorAction SilentlyContinue) {
    Stop-Service $name
    sc.exe delete $name | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "Deleting the service failed with exit code $LASTEXITCODE." }
}

if (Test-Path $target) { Remove-Item $target -Recurse -Force }
