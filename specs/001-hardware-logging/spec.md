# Feature Specification: Hardware Logging

**Feature Branch**: `001-hardware-logging`

**Created**: 2026-12-07

**Status**: Implemented

**Input**: User description: "A Windows service without UI that logs hardware readings every 15
seconds to a file, to diagnose why my laptop shows a BSOD."

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See the readings that preceded a crash (Priority: P1)

After a BSOD, the owner opens the log and reads the hardware state up to the moment of the crash.

**Why this priority**: This is the reason the service exists.

**Independent Test**: Let the service run, force a power-off, boot and inspect the log.

**Acceptance Scenarios**:

1. **Given** the machine has rebooted and nobody has logged in, **When** the service has run for a
   minute, **Then** new lines for CPU, memory, SSD, integrated GPU and dedicated GPU appear every
   15 seconds.
2. **Given** the service is running, **When** power is cut, **Then** the last line before the cut
   is intact and at most about 15 seconds old.
3. **Given** files exist for the previous and current hour, **When** a new hour begins, **Then** the
   older file is deleted and no more than two files remain.

### User Story 2 - Find service starts and the last crash code (Priority: P2)

The owner searches the log to see when the service started and what the previous BSOD was.

**Why this priority**: It ties the readings to restarts and gives the strongest single clue.

**Independent Test**: Restart the service and search the log.

**Acceptance Scenarios**:

1. **Given** the service is stopped, **When** it starts, **Then** it logs an entry containing
   `=== SERVICE STARTED ===`.
2. **Given** the Windows event log records a BSOD, **When** the service starts, **Then** it logs
   the time and stop code of the most recent one.
3. **Given** no BSOD is recorded, **When** the service starts, **Then** it logs that none was found.

### User Story 3 - Choose which indicators are collected (Priority: P3)

The owner switches individual indicators off in the settings file.

**Why this priority**: The service is useful with the defaults.

**Independent Test**: Switch one indicator off, restart and inspect the log.

**Acceptance Scenarios**:

1. **Given** an indicator is switched off, **When** the service restarts, **Then** it is neither
   queried nor logged.
2. **Given** all indicators of a component are off, **When** the service runs, **Then** that
   component is not accessed.

### Edge Cases

- A reading is not available on this hardware: it is logged as `n/a`.
- Reading one component fails: the failure is logged and the others continue.
- The Windows event log cannot be read: the failure is logged and the service continues.
- A reading hangs or crashes the machine: earlier components of that sample are already saved.
- A setting is invalid: the service logs the error and does not start. A missing setting is not an
  error; its default applies.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST run as a Windows service that starts at boot without a logged-in user,
  installed in a folder that only administrators can write to.
- **FR-002**: The system MUST take a sample every 15 seconds by default; the interval MUST be configurable
  in its own `Sampling` section of `appsettings.json`.
- **FR-003**: CPU: utilization, average frequency (approximate), core voltage, temperature. Without
  a sensor driver, voltage is `n/a` and the temperature is the ACPI thermal zone, labelled as such
  and not as a core maximum.
- **FR-004**: Memory: module temperature (`n/a` without a sensor driver).
- **FR-005**: SSD: activity, response time, temperature.
- **FR-006**: Integrated GPU: temperature (`n/a` without a sensor driver).
- **FR-007**: Dedicated GPU: temperature, hot spot temperature.
- **FR-008**: An enabled reading that is not available MUST be logged as `n/a`, never as 0 and never
  omitted.
- **FR-009**: A failure in one component MUST be logged and MUST NOT stop the others or the service.
- **FR-010**: Logs MUST be split into one file per hour, with old files deleted automatically.
- **FR-011**: Only the newest 2 hourly files are kept by default; the number MUST be configurable.
- **FR-012**: Each component's line MUST be on the physical disk before the next component is read.
- **FR-013**: On startup the system MUST log its version, the disabled indicators and the sensors
  found.
- **FR-014**: On startup the system MUST log the time and stop code of the most recent BSOD in the
  Windows event log, or that none was found.
- **FR-015**: Each indicator in FR-003 to FR-007, and FR-014, MUST have its own switch in
  `appsettings.json`, on by default.
- **FR-016**: A switched-off indicator MUST NOT be queried or logged.
- **FR-017**: The settings MUST be bound to a class, with the same defaults written in the class and
  in `appsettings.json`.
- **FR-018**: Settings are read at startup; changes take effect after a restart.
- **FR-019**: Every service start MUST log `=== SERVICE STARTED ===` before the startup report and the
  first sample. Messages from .NET itself may come before it.
- **FR-020**: Log lines MUST be human-readable, with a timestamp including UTC offset and `.` as the
  decimal separator.
- **FR-021**: Logs MUST be written to `%ProgramData%\ComputerDiagnostics\logs` by default.
- **FR-022**: The system MUST work with memory integrity enabled.
- **FR-023**: The system MUST NOT require a third-party kernel driver.
- **FR-024**: Every configuration section MUST be validated at startup. A settings file that is not valid
  JSON, an unknown section or key, a value of the
  wrong type or a value out of range MUST stop the service before it samples anything, with an error
  that names the setting. Rejecting settings MUST NOT delete any log file.

### Key Entities

- **Reading**: one named value with a unit, possibly unavailable.
- **Sample**: the readings of all enabled components taken in one interval.
- **Settings**: interval, retention, log folder and one switch per indicator.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: After a forced power-off, no more than about 15 seconds of readings are missing.
- **SC-002**: Total log size stays under 2 MB with default settings.
- **SC-003**: Available values are plausible when compared with HWMonitor at the same moment.
- **SC-004**: Every service start can be found by searching the retained log for
  `SERVICE STARTED`.

## Assumptions

- Target machine: a Windows 11 laptop with an Intel CPU, integrated and NVIDIA graphics and an
  NVMe SSD (RAID bus), with memory integrity on.
- The retained files hold between 1 and 2 hours of samples. The file covering a crash is deleted
  after 1 to 2 more hours of logging, so the owner copies the log folder soon after a BSOD. A start
  entry is deleted with its file.
- A spike between two samples is not recorded. Flushing cannot help if storage itself is failing.
- Many BSODs are driver or RAM faults that no sensor shows. The stop code and the minidump in
  `C:\Windows\Minidump` are the primary evidence.
- Out of scope: UI, charts, alerts, remote upload, dump analysis, fan or voltage control, power
  draw, AC/battery state, SSD used space, CPU thermal limit, memory utilization, GPU utilization,
  GPU memory used, live Windows events, committed memory, nonpaged pool. PawnIO support is deferred.
