# Research: One Line per Component

## Memory usage source

**Decision**: Windows `GlobalMemoryStatusEx`; usage is `(total - available) / total` of physical
memory.

**Rationale**: With PawnIO installed, LibreHardwareMonitor probes the memory modules over the SMBus
as soon as its memory session opens. No module reading is logged any more, so that access would be
risk without benefit on a machine that crashes. This also closes the open risk in 002.

**Alternatives**: keeping LibreHardwareMonitor `Total Memory` (probes the modules); a performance
counter (gives free bytes only, so the total is needed from elsewhere).

## CPU fallback without PawnIO

**Decision**: choose the fields once, at startup, from `IDriverStatus`. The fallback keeps today's
sources: the thermal zone and frequency counters and the library's total load.

**Alternative**: falling back whenever the driver readings are missing. It would change the layout
from sample to sample and hide a driver that stopped working.

## One CPU read per sample

The per-sample cache from 002 existed because two lines read the processor. With one `CPU` line it
has no work left. Load is still measured since the previous read.

## Acceptance results (2026-12-12)

The installed service, with PawnIO 2.2.0, logged the four lines with a value in every field and no
errors in the first minutes after the update. The first start failed as intended on the leftover
`Memory:Temperature` setting, until it was deleted.
