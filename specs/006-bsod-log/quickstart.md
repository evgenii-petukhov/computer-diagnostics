# Quickstart: Permanent BSOD Log

1. `dotnet test ComputerDiagnostics.sln` passes.
2. Publish and, as administrator, install. Restart the service twice. The hourly log has no `ERR`
   line, and `bsod.log` holds one entry per crash that Windows has on record (no file if there is
   none).
3. Optional, the only full proof: save all work, then force a crash with Sysinternals
   [NotMyFault](https://learn.microsoft.com/sysinternals/downloads/notmyfault) (**Crash** button).
   After the reboot, wait five minutes: `bsod.log` ends with an entry whose last lines are those
   logged just before the crash. Restart the service; the file is unchanged.

## Reading the BSOD log

The crashes and their stop codes:

```powershell
Select-String -Path C:\ProgramData\ComputerDiagnostics\logs\bsod.log -Pattern '^=== BSOD'
```
