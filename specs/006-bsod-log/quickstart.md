# Quickstart: Permanent BSOD Log

1. `dotnet test ComputerDiagnostics.sln` passes.
2. Publish and, as administrator, install. Restart the service twice. The hourly log has no `ERR`
   line, and `bsod.log` holds one entry per crash that Windows has on record (no file if there is
   none).
3. Optional, the only full proof: force a crash with Sysinternals
   [NotMyFault](https://learn.microsoft.com/sysinternals/downloads/notmyfault), preferably in a
   Hyper-V VM with the service installed, where only the guest crashes. Save all work, then run as
   administrator, from the folder of NotMyFault:

   ```powershell
   .\notmyfaultc64.exe /accepteula crash 1
   ```

   The machine crashes at once, with stop code `0x000000D1`. After the reboot, wait five minutes:
   `bsod.log` ends with an entry whose last lines are those logged just before the crash. Restart
   the service; the file is unchanged.

## Reading the BSOD log

The crashes and their stop codes:

```powershell
Select-String -Path C:\ProgramData\ComputerDiagnostics\logs\bsod.log -Pattern '^=== BSOD'
```
