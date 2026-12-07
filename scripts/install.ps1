#Requires -RunAsAdministrator
# Installs or updates the service under Program Files, which only administrators can write to,
# because the service runs as LocalSystem. Run publish.ps1 first.
$ErrorActionPreference = 'Stop'

$name = 'ComputerDiagnostics'
$source = Join-Path (Split-Path $PSScriptRoot -Parent) 'artifacts\publish'
$target = Join-Path $env:ProgramFiles $name
$executable = Join-Path $target 'ComputerDiagnostics.Worker.exe'

if (-not (Test-Path (Join-Path $source 'ComputerDiagnostics.Worker.exe'))) {
    throw "Nothing to install in '$source'. Run publish.ps1 first."
}

$service = Get-Service $name -ErrorAction SilentlyContinue
if ($service) { Stop-Service $name }

New-Item $target -ItemType Directory -Force | Out-Null

# An update keeps the installed settings.
$exclude = @()
if (Test-Path (Join-Path $target 'appsettings.json')) { $exclude = @('appsettings.json') }
Copy-Item (Join-Path $source '*') $target -Recurse -Force -Exclude $exclude

if (-not $service) {
    # The quotes matter: an unquoted path with spaces lets another program be started instead.
    New-Service -Name $name -DisplayName 'Computer Diagnostics' -BinaryPathName "`"$executable`"" `
        -Description 'Logs hardware readings to diagnose crashes.' -StartupType Automatic | Out-Null
}

# Restart twice after a failure, then give up, so that invalid settings do not loop.
sc.exe failure $name reset= 86400 actions= restart/60000/restart/60000// | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Setting the recovery actions failed with exit code $LASTEXITCODE." }

Start-Service $name
Get-Service $name
