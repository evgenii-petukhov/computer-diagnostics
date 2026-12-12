# Quickstart: Running Docker Containers

Needs Docker Desktop.

1. `dotnet test ComputerDiagnostics.sln` passes.
2. Run `dotnet run --project ComputerDiagnostics.Worker -- --Diagnostics:LogDirectory=<full path>`.
   With Docker stopped, `DOCK` is `n/a`.
3. Start Docker Desktop and a container (`docker run -d --name probe nginx`): the next `DOCK` line
   lists `probe(nginx)`. After `docker rm -f probe` it is gone.
4. Publish and, as administrator, install. Repeat check 3 against the installed log.

## Analysing after a crash

Show what appeared and disappeared between the last two samples of a log file:

```powershell
$lines = @(Select-String -Path <log file> -Pattern ' DOCK count=\d' | Select-Object -Last 2)
$before, $after = $lines | ForEach-Object { , (($_.Line -split 'names=', 2)[1] -split '\|') }
Compare-Object $before $after
```
