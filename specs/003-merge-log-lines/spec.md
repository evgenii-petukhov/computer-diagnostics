# Feature Specification: One Line per Component

**Feature Branch**: `003-merge-log-lines`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "Now I want to merge some log entries, such as CPU and CPU+, Memory and
Memory+, SSD and SSD+. Some indicators should be removed. See the target log sample below."
Added at review: "If PawnIO isn't installed you can provide fallback: 2026-12-12 08:00:04.547 +01:00
[INF] CPU  tempZone=47C load=2.4% freqAvg=1530MHz voltage=n/a"

```
2026-12-12 08:56:39.183 +01:00 [INF] CPU  maxTemp=42C maxVoltage=1.26V maxFreq=4308MHz maxLoad=9.7%
2026-12-12 08:56:39.184 +01:00 [INF] MEM  load=47.4%
2026-12-12 08:56:39.186 +01:00 [INF] SSD  temp=40C activity=0.0% responseTime=0.19ms
2026-12-12 08:56:39.320 +01:00 [INF] dGPU temp=43C hotSpot=47C
```

This replaces parts of [001-hardware-logging](../001-hardware-logging/spec.md) and
[002-pawnio-sensors](../002-pawnio-sensors/spec.md), which stay in force except where stated here.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Read one line per component (Priority: P1)

The owner reads each component's state from a single line that holds only the readings worth
keeping.

**Why this priority**: This is the whole change.

**Independent Test**: Run the service and compare a sample with the target above.

**Acceptance Scenarios**:

1. **Given** the service runs with default settings, **When** a sample is taken, **Then** it has
   exactly the lines `CPU`, `MEM`, `SSD` and `dGPU`, in that order, with the fields of the target.
2. **Given** PawnIO is not installed, **When** a sample is taken, **Then** the `CPU` line has
   `tempZone`, `load`, `freqAvg` and `voltage` instead, and the other lines are unchanged.
3. **Given** a settings file still has `Memory:Temperature`, **When** the service starts, **Then**
   it does not start and the error names that setting.

### Edge Cases

- A reading that is not available is `n/a`; a line is never left out because of it.
- A failed line does not stop the other lines.
- A hang or crash while reading the drive temperature loses the whole `SSD` line of that sample,
  including activity and response time.
- Retained log files may hold both the old and the new layout after an update.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Each sample MUST have these lines, in this order and with the fields in this order:

  | Line | Fields | Formerly |
  |------|--------|----------|
  | `CPU` | `maxTemp`, `maxVoltage`, `maxFreq`, `maxLoad` (with PawnIO) | `CPU+` |
  | `MEM` | `load` | `MEM+ load` |
  | `SSD` | `temp`, `activity`, `responseTime` | `SSD+ temp`, `SSD` |
  | `dGPU` | `temp`, `hotSpot` | unchanged |

- **FR-002**: These readings MUST be removed: memory temperature from both memory lines; and the drive
  temperature of the old `SSD` line, which was always `n/a` on this machine. The `CPU+`, `MEM+` and
  `SSD+` lines no longer exist.
- **FR-003**: A reading that stays MUST keep its meaning and format.
- **FR-004**: The settings MUST be one switch per remaining quantity. `Memory:Temperature` MUST be
  removed; a settings file that still has it is invalid, and the owner deletes it when updating.
- **FR-005**: A line whose switches are all off MUST NOT be logged, and its hardware MUST NOT be
  accessed.
- **FR-006**: The service MUST NOT access the memory modules. Memory usage MUST come from Windows.
- **FR-007**: Code used only by removed readings MUST be removed.
- **FR-008**: If PawnIO is not installed, the `CPU` line MUST instead have `tempZone`, `load`,
  `freqAvg` and `voltage`, as the old `CPU` line did; `voltage` is always `n/a`. Each switch covers
  the field for its quantity in both layouts.

## Success Criteria *(mandatory)*

- **SC-001**: A sample with default settings has four lines matching the target's layout, or, without
  PawnIO, the fallback `CPU` line and the other three.
- **SC-002**: Memory usage agrees with Task Manager's figure to within 2 percentage points.

## Assumptions

- `maxTemp`, `maxVoltage` and `maxFreq` keep their names, as in the target.
- The startup report, including `PawnIO:` and `Previous BSOD:`, is unchanged.
- The layout of the `CPU` line is chosen at startup, by whether PawnIO is installed. If it is
  installed but cannot be used, the fields that need it are `n/a`; there is no fallback.
- If the driver state cannot be read, the fallback is used.
