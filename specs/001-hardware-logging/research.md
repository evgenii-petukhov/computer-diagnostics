# Research: Hardware Logging

## Sensor driver

**Decision**: Start without one.

**Rationale**: Owner's choice, to avoid adding kernel code to a machine that is crashing.

**Alternatives**: PawnIO (deferred; would add CPU voltage, per-core temperature and frequency, and
possibly memory temperature, none verified). WinRing0 (known vulnerability). Intel Power Gadget
(discontinued).

## Logging to disk

**Decision**: Serilog file sink plus a flush-to-disk hook.

**Rationale**: The sink's default flush only reaches the Windows file cache, which a BSOD loses.

**Alternatives**: `flushToDiskInterval` (leaves a window between flushes).

## Retention

**Decision**: 2 hourly files. **Rationale**: Owner's choice.

## Probe results (not elevated, no PawnIO)

- LibreHardwareMonitor returns CPU load and NVIDIA temperatures, and lists no storage device.
- The thermal zone, processor performance and disk counters return values.

## Open risks

| Risk | Note |
|------|------|
| **Confirmed:** thermal zone does not follow CPU temperature | 47 C at idle and through 20 s at 100% load, 48 C at the end. Without a sensor driver there is no usable CPU temperature |
| **Confirmed:** SSD temperature unavailable | The installed service (LocalSystem) logs `n/a` too |
| Session 0: resolved | NVIDIA temperatures are read by the installed service |
| dGPU wake-up | Polling may keep the NVIDIA GPU awake; its switches avoid this |

## Acceptance results (2026-12-08)

The owner ran checks 1-7 of [quickstart.md](quickstart.md) on the installed service and reported
that all pass, with SSD temperature logged as `n/a`.

Check 3 includes whether `tempZone` follows the CPU temperature. A separate load test during
implementation showed that it barely moves, so the risk above stands.
