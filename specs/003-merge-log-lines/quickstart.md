# Quickstart: Verify One Line per Component

Run from the repository root.

## Before updating the installed service

Delete the `Temperature` line under `Indicators:Memory` in
`C:\Program Files\ComputerDiagnostics\appsettings.json` (administrator). Otherwise the service does
not start, and the log names the setting.

## Checks

1. `dotnet test ComputerDiagnostics.sln` passes.
2. `dotnet run --project ComputerDiagnostics.Worker --Diagnostics:LogDirectory=<full path>`, stop
   after a minute: each sample has the four lines of
   [contracts/log-format.md](contracts/log-format.md). With PawnIO installed but without
   administrator rights, the CPU fields other than `maxLoad` are `n/a`. The fallback line shows only
   on a machine without PawnIO; the tests cover it.
3. In that run, `MEM load` is within 2 points of Task Manager.
4. `.\scripts\publish.ps1`, then `.\scripts\install.ps1` as administrator.
5. In `C:\ProgramData\ComputerDiagnostics\logs`, the new samples have the four lines with values,
   and no `[ERR]` or `[FTL]` entries follow the start.
