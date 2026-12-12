# Quickstart: Running Process List

1. `dotnet test ComputerDiagnostics.sln` passes.
2. Run `dotnet run --project ComputerDiagnostics.Worker -- --Diagnostics:LogDirectory=<full path>`.
   Each sample ends with a `PROC` line; `count` is close to Task Manager's.
3. Start Notepad: the next `PROC` line lists `Notepad.exe`.
4. Publish and, as administrator, install. The installed log has the `PROC` line, with processes of
   the system and of the signed-in user.

## Analysing after a crash

Show what appeared and disappeared between the last two samples of a log file:

```powershell
$lines = @(Select-String -Path <log file> -Pattern ' PROC count=\d' | Select-Object -Last 2)
$before, $after = $lines | ForEach-Object { , (($_.Line -split 'names=', 2)[1] -split '\|') }
Compare-Object $before $after
```
