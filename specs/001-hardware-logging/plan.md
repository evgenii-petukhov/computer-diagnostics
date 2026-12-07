# Implementation Plan: Hardware Logging

**Branch**: `001-hardware-logging` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

## Summary

A .NET worker service samples each hardware component in turn and writes one line per component
through Serilog, forcing every line to the physical disk. No sensor driver is used.

## Technical Context

**Language/Version**: C#, .NET 10 (`net10.0-windows`)

**Primary Dependencies**: `LibreHardwareMonitorLib` 0.9.6, `System.Diagnostics.PerformanceCounter`,
`Serilog.Extensions.Hosting`, `Serilog.Sinks.File`, `Microsoft.Extensions.Hosting.WindowsServices`

**Storage**: Hourly text files

**Testing**: NUnit, Moq, FluentAssertions 7.x

**Target Platform**: Windows 11; the service runs as LocalSystem

**Project Type**: Windows service

**Performance Goals**: One sample every 15 seconds with negligible CPU use

**Constraints**: Flush to disk per line; no third-party kernel driver; memory integrity on

**Scale/Scope**: One machine, five components

## Constitution Check

| Principle | How the plan meets it |
|-----------|-----------------------|
| I. Spec First | No code until the spec is approved |
| II. Evidence Survives a Crash | Flush-to-disk stream hook, one line per component |
| III. Honest Readings | Nullable values; thermal zone logged as `tempZone` |
| IV. Small Footprint | No driver; disabled indicators are not queried |
| V. Testable Without Hardware | `IHardwareReader`, `ICounterReader`, `IEventLogReader`, collectors return data |

No violations.

## Project Structure

```text
specs/001-hardware-logging/
├── spec.md  plan.md  research.md  data-model.md  quickstart.md  tasks.md
└── contracts/log-format.md

ComputerDiagnostics.Worker/
├── Options/       # settings classes
├── Hardware/      # readers over LibreHardwareMonitor and performance counters
├── Collectors/    # one per component
├── Logging/       # Serilog setup and flush-to-disk hook
├── Startup/       # startup report and previous BSOD
└── Worker.cs

ComputerDiagnostics.Tests/
scripts/           # install and uninstall
```

**Structure Decision**: The existing worker project plus one test project.

## Design

### Collectors return data, the worker logs it

One collector per component, not per metric: the library refreshes a whole device at once.

```csharp
public interface IDataCollector
{
    string Component { get; }          // "CPU", "MEM", "SSD", "iGPU", "dGPU"
    bool IsEnabled { get; }            // false when all its indicators are off
    IReadOnlyList<Reading> Collect();  // enabled indicators only
}

public interface IHardwareReader       // the only code that touches LibreHardwareMonitor
{
    IReadOnlyList<SensorValue> Read(HardwareKind kind);
}

public interface ICounterReader        // the only code that touches performance counters
{
    float? Read(string category, string counter, string instance);
}
```

Implementations: `CpuCollector`, `MemoryCollector`, `StorageCollector`,
`IntegratedGpuCollector`, `DedicatedGpuCollector`.

`Worker` receives `IEnumerable<IDataCollector>` and on each tick of a `PeriodicTimer`:

```
foreach enabled collector:
    try    readings = collector.Collect(); log one line
    catch  log the error for that component
```

### Data sources

| Indicator | Source |
|-----------|--------|
| CPU utilization | LHM `CPU Total` |
| CPU frequency | Counters `Processor Information(_Total)`: `% Processor Performance` x `Processor Frequency` (base clock) |
| CPU voltage | None: `n/a` |
| CPU temperature | Counter `Thermal Zone Information\Temperature` (Kelvin) |
| Memory temperature | None: `n/a` |
| SSD activity | 100 - counter `PhysicalDisk\% Idle Time` |
| SSD response time | Counter `PhysicalDisk\Avg. Disk sec/Transfer`, in ms |
| SSD temperature | LHM storage; `n/a` if the drive is not visible |
| iGPU temperature | None found: `n/a` |
| dGPU temperature | LHM `GPU Core` |
| dGPU hot spot temperature | LHM `GPU Hot Spot` |

Disk counters use the system drive's instance, not `_Total`. Counters that average over time need
two reads: they are primed at startup and cover the interval since the previous sample.

### Writing to disk

`Serilog.Sinks.File` with `rollingInterval: Hour`, `retainedFileCountLimit` from settings,
`fileSizeLimitBytes: null`, and a `FileLifecycleHooks` subclass whose stream wrapper turns every
`Flush()` into `FileStream.Flush(flushToDisk: true)`. No `Serilog.Sinks.Async`. Rolling and
deletion happen on the first write of a new hour.

### Configuration validation

Each settings file is first checked on its own: it must be valid JSON, with no unknown section or
key and with values of the right JSON type. Then `Sampling` and `Diagnostics` are bound with `ErrorOnUnknownConfiguration`, so a misspelled key is
an error, and checked against the rules in [data-model.md](data-model.md). This happens in
`Program.cs` before the logger is configured and the host starts. On failure, the error is written
to the default log folder by a logger that deletes no files, and the process exits with a non-zero
code.

The template `Logging` section is removed from both `appsettings` files: Serilog does not use it.

### Previous BSOD

Read from the System log the newest event 1001 from `Microsoft-Windows-WER-SystemErrorReporting` and
the newest Kernel-Power event 41 with a non-zero `BugcheckCode`, and report whichever is newer.
Windows writes both after the reboot, so their time is logged as when the crash was recorded.

The event log is reached only through an interface, so the lookup and fallback can be tested:

```csharp
public interface IEventLogReader       // the only code that touches the Windows event log
{
    IEnumerable<EventEntry> ReadNewestFirst(string provider, int eventId);
}

public sealed record EventEntry(DateTimeOffset Time, IReadOnlyDictionary<string, string> Data);
```

### Later: PawnIO

If needed, `CpuCollector` can take per-core temperature, clocks and voltage from LHM. The
interfaces and settings stay the same.
