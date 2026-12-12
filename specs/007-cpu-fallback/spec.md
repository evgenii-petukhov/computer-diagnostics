# Feature Specification: CPU Fallback Without Core Readings

**Feature Branch**: `007-cpu-fallback`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "fix the maxFreq=0MHz reading [...] we can use fallback", with the line
`CPU  maxTemp=n/a maxVoltage=n/a maxFreq=0MHz maxLoad=44.7%`, seen in a virtual machine with PawnIO
installed.

This changes [003-merge-log-lines](../003-merge-log-lines/spec.md): the assumption that there is no
fallback when PawnIO is installed but cannot be used, and when the fallback of FR-008 applies.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Get usable CPU readings when the driver gives none (Priority: P1)

Where PawnIO is installed but reads nothing from the processor, the owner sees the readings that can
be had without it, and never a 0 that was not measured.

**Independent Test**: Run the service in a virtual machine with PawnIO installed.

**Acceptance Scenarios**:

1. **Given** PawnIO is installed and gives no core temperature, voltage or frequency, **When** a
   sample is taken, **Then** the `CPU` line has `tempZone`, `load`, `freqAvg` and `voltage`.
2. **Given** PawnIO gives at least one of the three, **When** a sample is taken, **Then** the `CPU`
   line has `maxTemp`, `maxVoltage`, `maxFreq` and `maxLoad`, and those not available are `n/a`.
3. **Given** a core reading is reported as 0, **When** a sample is taken, **Then** it is `n/a`.

### Edge Cases

- The processor cannot be read at all when the service starts: the fallback is used.
- The driver stops giving readings while the service runs: the fields stay and are `n/a`, until the
  next start.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The fallback `CPU` line of 003 FR-008 MUST also be used when PawnIO is installed but,
  at service start, gives no core temperature, no core voltage and no core frequency above 0.
- **FR-002**: The layout MUST be chosen once, at service start, and kept until the next start.
- **FR-003**: A core temperature, voltage or frequency of 0 or less MUST be logged as `n/a`.

## Success Criteria *(mandatory)*

- **SC-001**: In the virtual machine, no `CPU` line holds `maxFreq=0MHz`, and `load` is a measured
  value.
- **SC-002**: On the owner's machine the `CPU` line is unchanged.

## Assumptions

- A working driver gives at least one core reading from its first read.
- In the fallback, readings that the machine does not offer, such as a thermal zone in a virtual
  machine, are `n/a`.
- `PawnIO:` in the startup report still gives the installed version.
