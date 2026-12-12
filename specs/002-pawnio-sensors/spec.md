# Feature Specification: Missing Readings

**Feature Branch**: `002-pawnio-sensors`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "Retrieve the information missing in the log file, such as max CPU
temperature, voltage, frequency and load across cores, SSD temperature, and memory usage. Use the
PawnIO driver, unless LibreHardwareMonitor is able to expose it without the driver. Leave the
current logs as is, except for iGPU temperature - it can be removed - to compare the existing logs -
I'll decide what indicators should stay in the next feature."

This adds to [001-hardware-logging](../001-hardware-logging/spec.md), which stays in force except
where stated here.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See CPU core readings (Priority: P1)

The owner sees the highest temperature, voltage, frequency and load across the CPU cores, next to
the readings logged today.

**Why this priority**: There is no usable CPU temperature today.

**Independent Test**: With PawnIO installed, load the CPU and compare the log with HWMonitor.

**Acceptance Scenarios**:

1. **Given** PawnIO is installed, **When** a sample is taken, **Then** a `CPU+` line shows the
   maximum temperature, voltage, frequency and load across cores.
2. **Given** PawnIO is installed, **When** all cores are busy, **Then** the maximum temperature
   rises.
3. **Given** PawnIO is not installed, **When** a sample is taken, **Then** the readings that need it
   are `n/a` and everything else is logged.

### User Story 2 - See SSD temperature and memory usage (Priority: P2)

**Why this priority**: These need no driver and fill the other gaps.

**Independent Test**: Run the service without PawnIO and inspect the log.

**Acceptance Scenarios**:

1. **Given** the service runs, **When** a sample is taken, **Then** an `SSD+` line shows the drive
   temperature.
2. **Given** the service runs, **When** a sample is taken, **Then** a `MEM+` line shows memory
   usage.

### User Story 3 - Compare with the existing readings (Priority: P1)

**Why this priority**: The owner's condition for this change.

**Independent Test**: Compare a sample with one taken before the change.

**Acceptance Scenarios**:

1. **Given** the new version runs, **When** a sample is taken, **Then** the `CPU`, `MEM`, `SSD` and
   `dGPU` lines have the same names, order, meaning and sources as before, there is no `iGPU`
   line, and each new line follows the existing line of its component.
2. **Given** the service starts, **When** the startup report is written, **Then** it says whether
   PawnIO is installed and which version.

### Edge Cases

- The CPU readings that need PawnIO are `n/a` if the driver is missing or blocked.
- A failure in a new reading does not stop the other lines.
- A crash during a reading keeps the lines already written for that sample. New lines sit between
  the existing ones, so a crash during a new reading loses the existing lines after it. The
  processor is read once for both CPU lines, before the first of them is written.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Each sample MUST have a `CPU+` line with the maximum core temperature, maximum core
  voltage, maximum core clock and maximum load of any logical processor.
- **FR-002**: Each sample MUST have a `MEM+` line with physical memory usage in percent and the
  highest memory module temperature.
- **FR-003**: Each sample MUST have an `SSD+` line with the system drive temperature.
- **FR-004**: The lines MUST come in this order: `CPU`, `CPU+`, `MEM`, `MEM+`, `SSD`, `SSD+`, `dGPU`.
- **FR-005**: The `CPU`, `MEM`, `SSD` and `dGPU` lines MUST NOT change, including the fields that stay
  `n/a`.
- **FR-006**: A reading MUST come from LibreHardwareMonitor without the driver where it can expose
  it, and from LibreHardwareMonitor with PawnIO otherwise. Where neither can, a Windows source MUST
  be used.
- **FR-007**: PawnIO MUST be optional. Without it the service MUST start and log every other
  reading. This replaces FR-023 of 001.
- **FR-008**: The owner installs PawnIO. The service and its scripts MUST NOT install it.
- **FR-009**: The startup report MUST state the PawnIO version, or that it is not installed.
- **FR-010**: Each quantity MUST have one switch, on by default, which covers both the existing and
  the new field for it. A switched-off quantity MUST NOT be queried or logged.
- **FR-011**: Unavailable readings MUST be `n/a`, never 0.
- **FR-012**: The system MUST keep working with memory integrity enabled.
- **FR-013**: The `iGPU` line MUST NOT be logged. This removes FR-006 of 001.
- **FR-014**: Everything for the integrated graphics, including its settings section, MUST be
  removed. A settings file that still has the section is invalid; the owner deletes it when
  updating.

## Success Criteria *(mandatory)*

- **SC-001**: With PawnIO installed, maximum core temperature, voltage and clock have values that
  are plausible next to HWMonitor at the same moment.
- **SC-002**: SSD temperature, memory usage and maximum load have values with or without PawnIO.
- **SC-003**: Total log size stays under 2 MB with default settings.

## Assumptions

- "Max across cores" means one value per quantity: the highest among the cores at sample time.
- "Memory usage" means the share of physical memory in use.
- The existing and new readings are logged side by side. Which indicators stay is decided in a
  later feature.
- Core voltage is the voltage the CPU requests (VID), not a measurement on the board.
- Memory module temperature may stay `n/a` even with PawnIO: not every module has a sensor.
- Out of scope: integrated GPU temperature.
