# Feature Specification: Permanent BSOD Log

**Feature Branch**: `006-bsod-log`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "In addition to the existing hour log, I want create a new log which will
preserve permanently where all BSOD will be logged with the most recent log entries from the hour
log - I mean all the indicators logged just before the BSOD occured. [...] each time the service
worker starts, it should check if BSOD occured in the last run (already implemented), if so, it
should extract the most recent log entries and copy them to the BSOD log. Verify the suggested
approach. You should avoid duplications in the BSOD log if the service was restarted manually
several times."

This adds to [001-hardware-logging](../001-hardware-logging/spec.md). The hourly logs and their
lines are unchanged.

The suggested approach is kept, with corrections explained in [research.md](research.md).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Keep the readings that preceded each crash (Priority: P1)

Days after a BSOD, when the hourly logs are long gone, the owner opens one file and sees every
crash with the readings that preceded it.

**Independent Test**: Crash the machine, boot, and open the BSOD log.

**Acceptance Scenarios**:

1. **Given** the machine crashed while the service was logging, **When** the service starts after the
   reboot, **Then** the BSOD log has one entry with the stop code and the lines of the last 2 minutes
   before the crash.
2. **Given** that entry exists, **When** the service is restarted any number of times, **Then** the
   BSOD log is unchanged.
3. **Given** the machine was shut down or restarted normally, or lost power, **When** the service
   starts, **Then** nothing is added.
4. **Given** Windows records the stop code only after the service has started, **When** the service
   has run for five minutes, **Then** the entry is there.
5. **Given** the switch is off, **When** the service runs, **Then** the BSOD log is not touched.

### Edge Cases

- The machine crashes again before the service starts: each crash gets its own entry, and only the
  one during which the service was logging has lines.
- No lines survive from before a crash (it happened before the service first logged, or the files are
  gone): the entry has the stop code and says that there are no lines.
- The service had been stopped some time before the crash: the entry shows the last lines of that
  session, and their timestamps show the gap.
- The machine crashes while the entry is being written: the next start writes it again.
- The owner deletes the BSOD log: it is rebuilt from the crashes Windows still has on record, without
  lines for those whose hourly files are gone.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The system MUST keep a file `bsod.log` in the log folder and MUST never delete, rotate
  or shorten it.
- **FR-002**: Every BSOD that Windows has on record with a stop code MUST have exactly one entry,
  however often the service starts.
- **FR-003**: An entry MUST give the stop code, the time Windows recorded it and the time of the
  restart that followed, then the hourly log lines, unchanged, of the last 2 minutes logged before
  the crash. The number of minutes MUST be configurable.
- **FR-004**: The lines MUST come only from the Windows session that crashed, never from an earlier
  or a later one.
- **FR-005**: The lines MUST be read before the service writes its first log line, so that deleting
  old hourly files cannot remove them first.
- **FR-006**: Crashes MUST be looked for at start and once more five minutes later.
- **FR-007**: An entry MUST be written to disk completely or not at all.
- **FR-008**: A failure MUST be logged and MUST NOT stop the service. If the hourly files or the event
  log cannot be read, no entry without lines may be written; the next start tries again.
- **FR-009**: `Diagnostics:BsodLog:Enabled` MUST switch the feature on and off, and be on by default.
  When off, nothing is read for it. A settings file without the section is valid.

## Success Criteria *(mandatory)*

- **SC-001**: After a BSOD, the entry's last line is the last line of the hourly log before the crash.
- **SC-002**: Ten restarts of the service leave one entry per crash.

## Assumptions

- A BSOD is an unexpected restart for which Windows records a non-zero stop code. A power cut, a
  forced power-off and a hang have none and get no entry.
- At about 2 KB per sample, an entry with the default settings is under 20 KB.
- The startup line `Previous BSOD:` of the hourly log is unchanged.
