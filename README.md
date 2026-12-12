# Computer Diagnostics

A Windows service without a UI that logs hardware readings every 15 seconds, to help find out why a
laptop shows a BSOD. Every line is flushed to the physical disk as it is written, so the readings
before a crash survive it.

## What is logged

| Line | Readings |
|------|----------|
| `CPU` | Thermal zone temperature, utilization, average frequency (approximate), voltage |
| `CPU+` | Highest core temperature, voltage, frequency and load across the cores |
| `MEM` | Temperature |
| `MEM+` | Usage, module temperature |
| `SSD` | Activity, response time, temperature |
| `SSD+` | Temperature of the system drive, as Windows reports it |
| `dGPU` | Temperature, hot spot temperature |

The `+` lines were added later and are logged next to the original ones for comparison.

Each start is marked with `=== SERVICE STARTED ===`, followed by the version, the PawnIO version,
the sensors found and the stop code of the previous BSOD.

```
2026-12-07 14:03:15.120 +01:00 [INF] CPU  tempZone=48C load=12.4% freqAvg=1720MHz voltage=n/a
2026-12-07 14:03:15.131 +01:00 [INF] CPU+ maxTemp=59C maxVoltage=1.23V maxFreq=4408MHz maxLoad=30.0%
2026-12-07 14:03:15.138 +01:00 [INF] MEM  temp=n/a
2026-12-07 14:03:15.140 +01:00 [INF] MEM+ load=49.1% temp=n/a
2026-12-07 14:03:15.161 +01:00 [INF] SSD  activity=0.8% responseTime=0.11ms temp=n/a
2026-12-07 14:03:15.170 +01:00 [INF] SSD+ temp=39C
2026-12-07 14:03:15.204 +01:00 [INF] dGPU temp=44C hotSpot=48C
```

## Sensor driver

`CPU+` temperature, voltage and frequency need the [PawnIO](https://pawnio.eu) driver. It is
optional: without it those readings are `n/a` and everything else is logged. The service does not
install it. To add it, run this as administrator:

```powershell
winget install namazso.PawnIO
Restart-Service ComputerDiagnostics
```

PawnIO is a kernel driver on a machine that is being diagnosed for crashes, so note when you
installed it.

## Limitations

- `tempZone` is a temperature zone defined by the firmware, not a CPU core temperature. On the
  machine this was built for it barely changes under load; use `CPU+ maxTemp` to judge overheating.
- `CPU+ maxVoltage` is the voltage the CPU requests, not one measured on the board.
- `CPU voltage`, `MEM temp` and `SSD temp` are `n/a` on the machine this was built for, and so is
  `MEM+ temp`, also with PawnIO.
- A spike between two samples is not recorded.
- If the log folder cannot be written to, the service keeps running without logging.
- A sensor read that hangs stops further sampling.
- A crash while a line is being read loses that line and the ones after it in that sample.

## Install

Requires Windows and the .NET 10 SDK.

```powershell
.\scripts\publish.ps1     # builds into artifacts\publish
.\scripts\install.ps1     # run as administrator
```

The service is installed in `C:\Program Files\ComputerDiagnostics`, starts at boot and appears as
**Computer Diagnostics**. Run both scripts again to update it; the installed settings are kept.

To remove it, run `.\scripts\uninstall.ps1` as administrator. The logs are kept.

## Logs

Logs are in `C:\ProgramData\ComputerDiagnostics\logs`. `ProgramData` is a hidden folder, so paste
the path into Explorer's address bar.

There is one file per hour and only the newest two are kept.

### After a BSOD

**Copy the log folder soon after restarting.** The file that covers the crash is deleted after one
to two more hours of logging. Copy the dump file from `C:\Windows\Minidump` as well: it usually says
more about the cause than the readings do.

## Configuration

Edit `C:\Program Files\ComputerDiagnostics\appsettings.json` as administrator, then run
`Restart-Service ComputerDiagnostics`.

| Setting | Default | Allowed |
|---------|---------|---------|
| `Sampling:IntervalSeconds` | 15 | 1 to 3600 |
| `Diagnostics:RetainedFileCount` | 2 | 1 to 168 |
| `Diagnostics:LogDirectory` | `null` (the folder above) | `null` or a full path |
| `Diagnostics:Indicators:*` | `true` | `true` or `false` |

There is one indicator per quantity, so `Cpu:Temperature` covers both `tempZone` and `maxTemp`. A
switched-off indicator is neither read nor logged. One exception: with PawnIO installed, the memory
modules are probed unless both `Memory:Utilization` and `Memory:Temperature` are off.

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
The service is specified in [specs/001-hardware-logging](specs/001-hardware-logging/spec.md), and the
`+` lines in [specs/002-pawnio-sensors](specs/002-pawnio-sensors/spec.md).
