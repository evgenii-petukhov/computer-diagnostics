# Implementation Plan: Missing Readings

**Branch**: `002-pawnio-sensors` | **Date**: 2026-12-12 | **Spec**: [spec.md](spec.md)

## Summary

Three new collectors add the `CPU+`, `MEM+` and `SSD+` lines, each after the existing line of its
component.
`IntegratedGpuCollector` is deleted. The other existing collectors behave as before; `StorageCollector`
now shares the system disk lookup with the drive temperature.

## Technical Context

As in [001](../001-hardware-logging/plan.md). No new NuGet packages. New optional prerequisite:
the PawnIO driver.

## Constitution Check

| Principle | How the plan meets it |
|-----------|-----------------------|
| I. Spec First | No code until the spec is approved |
| II. Evidence Survives a Crash | Each line is flushed before the next collector runs |
| III. Honest Readings | `n/a` when missing |
| IV. Small Footprint | The owner has decided to use PawnIO; switched-off readings are not queried |
| V. Testable Without Hardware | New drive temperature interface; collectors return data |

No violations.

## Design

### Collectors

`IntegratedGpuCollector`, its registration and its tests are removed. Each new collector is
registered after the existing one of its component:

| Collector | Line | Readings | Source |
|-----------|------|----------|--------|
| `CpuCoreCollector` | `CPU+` | `maxTemp` | LHM temperature `Core Max` |
| | | `maxVoltage` | Highest LHM voltage named `CPU Core...` |
| | | `maxFreq` | Highest LHM clock named `CPU Core #...` |
| | | `maxLoad` | LHM load `CPU Core Max` |
| `MemoryUsageCollector` | `MEM+` | `load` | LHM `Total Memory` load `Memory` |
| | | `temp` | Highest LHM module temperature, not a limit |
| `DriveTemperatureCollector` | `SSD+` | `temp` | `IDriveTemperatureReader` |

`CpuCoreCollector` primes the load read, as the existing CPU collector does.

### Removed setting

The `IntegratedGpu` options are removed. Unknown keys stop the service and updates keep the
installed `appsettings.json`, so the owner deletes the section there when updating.

### Hardware access

- `HardwareKind` gains `Memory`, which skips the `Virtual Memory` device.
- `PerSampleHardwareReader` wraps the library reader and refreshes each kind once per sample, so
  `CPU` and `CPU+` use the same read (see [research.md](research.md)). `Worker` marks the start of
  each sample through `ISampleBoundary`.
- `SensorKind` gains `Voltage` and `Clock`.

```csharp
public interface IDriveTemperatureReader   // the only code that queries drive properties
{
    float? Read(int driveNumber);          // null if the drive does not report one
}
```

The implementation opens `\\.\PhysicalDrive<n>` with no access rights and sends
`IOCTL_STORAGE_QUERY_PROPERTY` for `StorageDeviceTemperatureProperty`. The drive number comes from
the system disk's counter instance (`0 C:` gives 0).

### Startup report

Adds `PawnIO: <version>` or `PawnIO: not installed`, through a small interface so that it can be
tested.

### Deployment

PawnIO is installed by hand, then the service is restarted. Scripts are unchanged.
