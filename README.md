# Computer Diagnostics

A Windows service without a UI that logs hardware readings every 15 seconds, to help find out why a
laptop shows a BSOD. Every line is flushed to the physical disk as it is written, so the readings
before a crash survive it.

## What is logged

| Line | Readings |
|------|----------|
| `CPU` | Utilization, average frequency (approximate), voltage, thermal zone temperature |
| `MEM` | Temperature |
| `SSD` | Activity, response time, temperature |
| `iGPU` | Temperature |
| `dGPU` | Temperature, hot spot temperature |

Each start is marked with `=== SERVICE STARTED ===`, followed by the version, the sensors found and
the stop code of the previous BSOD.

```
2026-12-07 14:03:15.120 +01:00 [INF] CPU  load=12.4% freqAvg=1720MHz voltage=n/a tempZone=47C
2026-12-07 14:03:15.138 +01:00 [INF] MEM  temp=n/a
2026-12-07 14:03:15.161 +01:00 [INF] SSD  activity=0.8% responseTime=0.11ms temp=n/a
2026-12-07 14:03:15.179 +01:00 [INF] iGPU temp=n/a
2026-12-07 14:03:15.204 +01:00 [INF] dGPU temp=44C hotSpot=48C
```

## Limitations

- No kernel sensor driver is used, so CPU voltage and the memory and integrated GPU temperatures are
  always `n/a`. SSD temperature depends on the drive and is `n/a` on the machine this was built for.
- `tempZone` is a temperature zone defined by the firmware, not a CPU core temperature. On the
  machine this was built for it barely changes under load, so do not use it to rule out overheating.
- A spike between two samples is not recorded.
- If the log folder cannot be written to, the service keeps running without logging.
- A sensor read that hangs stops further sampling.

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

A switched-off indicator is neither read nor logged.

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
The specification of the service is in [specs/001-hardware-logging](specs/001-hardware-logging/spec.md).
