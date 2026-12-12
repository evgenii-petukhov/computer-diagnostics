# Research: Missing Readings

## Probe results (2026-12-12, not elevated, PawnIO not installed)

| Source | Result |
|--------|--------|
| LHM CPU load | `CPU Core Max` has a value |
| LHM CPU temperature | `Core Max` and per-core sensors listed, no values |
| LHM CPU clock | `CPU Core #1`-`#8` listed, no values |
| LHM CPU voltage | No sensor listed |
| LHM memory | `Total Memory` (`/ram`) and `Virtual Memory` (`/vram`), each with a `Memory` load. No module sensors |
| LHM storage | No drive listed |
| Windows drive temperature query (`StorageDeviceTemperatureProperty`) | 44 C, no admin rights needed |

## Sources

**SSD temperature**: the Windows query. **Rationale**: LibreHardwareMonitor does not see the drive,
and a driver does not change that. **Alternative**: `Get-StorageReliabilityCounter` (needs admin
rights and WMI or PowerShell).

**Memory usage**: LibreHardwareMonitor `Total Memory`, which needs no driver. `Virtual Memory` must
be excluded, or the committed figure would be logged as usage.

**CPU**: LibreHardwareMonitor. Maximum load needs no driver; temperature, voltage and frequency
need PawnIO.

## One CPU read per sample

LibreHardwareMonitor computes load since the previous update. Updating the CPU twice per sample
would leave the second update with a window of milliseconds. The reader therefore refreshes once per
sample and both CPU lines use the result. **Alternative**: a second library session (reads the
hardware twice and needs a second `HardwareKind`).

## PawnIO

Installed by the owner with `winget install namazso.PawnIO` (2.2.0 at the time of writing).
LibreHardwareMonitor 0.9.6 exposes `PawnIo.IsInstalled` and `PawnIo.Version`.

## Acceptance results (2026-12-12)

The owner installed PawnIO, ran the quickstart and reported that all checks pass. The installed
service's log then showed, over its first 18 samples with the driver:

| Reading | Range |
|---------|-------|
| `maxTemp` | 41 to 59 C |
| `maxVoltage` | 0.73 to 1.27 V |
| `maxFreq` | 1302 to 4508 MHz |
| `maxLoad` | 4.6 to 30 % |
| `tempZone` (all samples in the retained logs) | 47 to 49 C |

`SSD+ temp` had a value in every one of those samples, `MEM+ temp` in none. The sensor names in
the collectors needed no correction.

## Open risks

| Risk | Note |
|------|------|
| **Confirmed:** no memory module temperature | `MEM+ temp` is `n/a` with PawnIO. The cause (no sensor, or modules not detected) was not determined |
| Driver read before the `CPU` line | Once installed, the refresh for `load` also reads the driver sensors used by `CPU+`, so a crash there loses that sample |
| Driver on a crashing machine | Note the install date, so a change in the crashes can be attributed |
| Module sensors use the SMBus | With PawnIO installed, the library probes the modules when it opens the memory session, even with `Memory:Temperature` off. Only switching off both `Memory:Utilization` and `Memory:Temperature` avoids it. This falls short of FR-010; to be decided |
