# Computer Diagnostics

A Windows service without a UI that logs hardware readings, the running processes and Docker
containers every 15 seconds, to help find out why a laptop shows a BSOD. Every line is flushed to
the physical disk as it is written, so what was logged before a crash survives it. The last readings
before each BSOD are also kept permanently, in [the BSOD log](#the-bsod-log).

## What is logged

| Line | Readings |
|------|----------|
| `CPU` | Highest core temperature, voltage, frequency and load across the cores |
| `MEM` | Usage |
| `SSD` | Temperature, activity and response time of the system drive |
| `dGPU` | Temperature, hot spot temperature |
| `PROC` | Number of running processes and their file names |
| `DOCK` | Number of running Docker containers, and their names and images |

Without the [PawnIO](https://pawnio.eu) driver the `CPU` line holds other readings, see
[Sensor driver](#sensor-driver).

Each start is marked with `=== SERVICE STARTED ===`, followed by the version, the PawnIO version,
the sensors found and the stop code of the previous BSOD.

```
2026-12-07 14:03:15.120 +01:00 [INF] CPU  maxTemp=59C maxVoltage=1.23V maxFreq=4408MHz maxLoad=30.0%
2026-12-07 14:03:15.138 +01:00 [INF] MEM  load=49.1%
2026-12-07 14:03:15.161 +01:00 [INF] SSD  temp=39C activity=0.8% responseTime=0.11ms
2026-12-07 14:03:15.204 +01:00 [INF] dGPU temp=44C hotSpot=48C
2026-12-07 14:03:15.211 +01:00 [INF] PROC count=9 names=chrome.exe*3|explorer.exe|My Tool.exe|svchost.exe*3|System
2026-12-07 14:03:15.320 +01:00 [INF] DOCK count=2 names=cache(redis:7)|web(nginx:latest)
```

In the `PROC` line, names are separated by `|` and sorted, and `chrome.exe*3` stands for three
processes with that name.

In the `DOCK` line, each running container is written as `name(image)`. `count=0` means that Docker
answered and no container is running; `n/a` means that it could not be asked, usually because it is
not running. The service does not start Docker, and gives up on an answer after 5 seconds.

## Sensor driver

The core temperature, voltage and frequency need the PawnIO driver. It is optional: without it the
`CPU` line shows the firmware's temperature zone, the total load and the average frequency
(approximate) instead, and the other lines are unchanged:

```
2026-12-07 14:03:15.120 +01:00 [INF] CPU  tempZone=48C load=12.4% freqAvg=1720MHz voltage=n/a
```

The same line is logged if the driver is installed but gives no core reading when the service starts,
as in a virtual machine.

The service does not install the driver. To add it, run this as administrator:

```powershell
winget install namazso.PawnIO
Restart-Service ComputerDiagnostics
```

PawnIO is a kernel driver on a machine that is being diagnosed for crashes, so note when you
installed it.

## Limitations

- `maxVoltage` is the voltage the CPU requests, not one measured on the board.
- `tempZone`, logged without PawnIO, is a temperature zone defined by the firmware, not a CPU core
  temperature. On the machine this was built for it barely changes under load.
- Memory module temperature is not logged: the machine this was built for reports none.
- A spike between two samples is not recorded, nor is a process or container that starts and ends
  between them.
- A Docker engine installed inside a WSL distribution, without Docker Desktop, is not queried.
- If the log folder cannot be written to, the service keeps running without logging.
- A sensor read that hangs stops further sampling.
- A crash while a line is being read loses that line and the ones after it in that sample.
- The BSOD log only has crashes for which Windows records a stop code. A power cut, a forced
  power-off or a hang gets no entry, and neither does a crash so severe that no code is saved.

## Install

Requires Windows and the .NET 10 SDK.

```powershell
.\scripts\publish.ps1     # builds into artifacts\publish
.\scripts\install.ps1     # run as administrator
```

The service is installed in `C:\Program Files\ComputerDiagnostics`, starts at boot and appears as
**Computer Diagnostics**. Run both scripts again to update it; the installed settings are kept. If an
update removes a setting, delete it from the installed `appsettings.json`, or the service will not
start; the log names the setting.

To remove it, run `.\scripts\uninstall.ps1` as administrator. The logs are kept.

## Logs

Logs are in `C:\ProgramData\ComputerDiagnostics\logs`. `ProgramData` is a hidden folder, so paste
the path into Explorer's address bar.

There is one file per hour and only the newest two are kept. `bsod.log`, in the same folder, is never
deleted.

### The BSOD log

When the service starts after a BSOD, it adds one entry to `bsod.log`: the stop code, the times, and
the lines of the last 2 minutes logged before the crash.

```
=== BSOD 0x000000D1 | recorded 2026-12-14 21:07:40 +01:00 | restarted 2026-12-14 21:07:12 +01:00 | id 2026-12-14T20:07:12Z ===
=== Last 2 minutes logged before the crash ===
2026-12-14 21:06:45.002 +01:00 [INF] CPU  maxTemp=71C maxVoltage=1.21V maxFreq=4208MHz maxLoad=88.0%
...
=== END ===
```

Restarting the service does not repeat an entry. Crashes that Windows still has on record from
before are added too, without readings if their hourly files are gone. To list the crashes:

```powershell
Select-String -Path C:\ProgramData\ComputerDiagnostics\logs\bsod.log -Pattern '^=== BSOD'
```

### After a BSOD

**To see more than the BSOD log holds, copy the log folder soon after restarting.** The hourly file
that covers the crash is deleted after one to two more hours of logging. Copy the dump file from
`C:\Windows\Minidump` as well: it usually says more about the cause than the readings do.

To see which processes started or ended between the last two samples of a log file (for containers,
replace `PROC` with `DOCK`):

```powershell
$lines = @(Select-String -Path <log file> -Pattern ' PROC count=\d' | Select-Object -Last 2)
$before, $after = $lines | ForEach-Object { , (($_.Line -split 'names=', 2)[1] -split '\|') }
Compare-Object $before $after
```

`<=` marks an entry of the earlier sample only, `=>` of the later one only. A changed number of
processes with the same name shows as both.

## Configuration

Edit `C:\Program Files\ComputerDiagnostics\appsettings.json` as administrator, then run
`Restart-Service ComputerDiagnostics`.

| Setting | Default | Allowed |
|---------|---------|---------|
| `Sampling:IntervalSeconds` | 15 | 1 to 3600 |
| `Diagnostics:RetainedFileCount` | 2 | 1 to 168 |
| `Diagnostics:LogDirectory` | `null` (the folder above) | `null` or a full path |
| `Diagnostics:Indicators:*` | `true` | `true` or `false` |
| `Diagnostics:BsodLog:Enabled` | `true` | `true` or `false` |
| `Diagnostics:BsodLog:Minutes` | 2 | 1 to 60 |

There is one indicator per quantity, so `Cpu:Temperature` covers both `maxTemp` and `tempZone`. A
switched-off indicator is neither read nor logged. `Processes` switches the `PROC` line and
`DockerContainers` the `DOCK` line.

The service does not start if a settings file is not valid JSON, has an unknown section or key, or
has a value that is not allowed. The reason is written to the default log folder.

## Development

```powershell
dotnet build ComputerDiagnostics.sln
dotnet test ComputerDiagnostics.sln
dotnet run --project ComputerDiagnostics.Worker -- --Diagnostics:LogDirectory=C:\Temp\diagnostics-logs
```

A console run writes to the log file, not to the console.

The project follows spec-driven development with [GitHub Spec Kit](https://github.com/github/spec-kit).
The service is specified in [specs/001-hardware-logging](specs/001-hardware-logging/spec.md), changed
by [002-pawnio-sensors](specs/002-pawnio-sensors/spec.md),
[003-merge-log-lines](specs/003-merge-log-lines/spec.md),
[004-process-list](specs/004-process-list/spec.md),
[005-docker-containers](specs/005-docker-containers/spec.md),
[006-bsod-log](specs/006-bsod-log/spec.md) and
[007-cpu-fallback](specs/007-cpu-fallback/spec.md), the later ones taking precedence.
