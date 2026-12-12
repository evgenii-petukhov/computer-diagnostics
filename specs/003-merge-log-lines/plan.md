# Implementation Plan: One Line per Component

**Branch**: `003-merge-log-lines` | **Spec**: [spec.md](spec.md)

## Summary

Keep one collector per line, merge or delete the others, and remove what only they used.

## Technical Context

As in [002](../002-pawnio-sensors/plan.md): .NET 10 Windows service, Serilog,
LibreHardwareMonitorLib 0.9.6, NUnit, Moq, FluentAssertions 7. No new packages.

## Constitution Check

| Principle | Result |
|-----------|--------|
| Spec first | Spec before code; owner approval needed |
| Evidence survives a crash | Unchanged: one flushed line per component |
| Honest readings | Unchanged |
| Small footprint | Improved: no memory module access, fewer counters |
| Testable without hardware | The new memory source sits behind an interface |

## Changes

**Collectors** (`ComputerDiagnostics.Worker/Collectors/`)

| Now | After |
|-----|-------|
| `CpuCollector`, `CpuCoreCollector` | merged into `CpuCollector`, line `CPU`; `IDriverStatus` picks the fields at startup |
| `MemoryCollector` | deleted |
| `MemoryUsageCollector` | renamed to `MemoryCollector`, line `MEM`, load only |
| `StorageCollector` | takes over the drive temperature; `temp` comes first |
| `DriveTemperatureCollector`, `SystemDisk` | deleted; `SystemDisk` moves into `StorageCollector` |
| `DedicatedGpuCollector` | unchanged |

**Hardware** (`ComputerDiagnostics.Worker/Hardware/`)

- Add `IMemoryReader` and `WindowsMemoryReader` (`GlobalMemoryStatusEx`).
- Remove `HardwareKind.Memory` and `HardwareKind.Storage`.
- Remove `PerSampleHardwareReader` and `ISampleBoundary`: each kind of hardware is now read by one
  collector, once per sample. `Worker` no longer marks samples.

**Settings**: remove `MemoryIndicators.Temperature` from the class and `appsettings.json`.

**Documents**: `README.md` and `CLAUDE.md`.

See [research.md](research.md), [data-model.md](data-model.md),
[contracts/log-format.md](contracts/log-format.md) and [quickstart.md](quickstart.md).
