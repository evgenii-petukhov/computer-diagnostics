# Feature Specification: Running Process List

**Feature Branch**: `004-process-list`

**Created**: 2026-12-12

**Status**: Implemented

**Input**: User description: "In addition to the information which is already logged, I want to log
all running processes. Only filenames, full path isn't required. The format doesn't matter. however,
in my understanding, it should be a single line, filenames should be split one from another with a
separator. The format should be easy to analize after BSOD occurs."

This adds to [003-merge-log-lines](../003-merge-log-lines/spec.md). The existing lines are unchanged.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - See what was running before a crash (Priority: P1)

After a BSOD, the owner opens the log and sees which programs were running in the last samples
before it, and can compare them with earlier samples.

**Why this priority**: This is the whole change.

**Independent Test**: Run the service, start a program, and check that it appears in the next sample.

**Acceptance Scenarios**:

1. **Given** default settings, **When** a sample is taken, **Then** it ends with one `PROC` line
   listing the file name of every running process.
2. **Given** several processes have the same file name, **When** a sample is taken, **Then** the name
   appears once, followed by how many there are.
3. **Given** a program was started or closed between two samples, **When** the two lines are split at
   the separator and compared, **Then** the difference is that program's processes.
4. **Given** the switch is off, **When** a sample is taken, **Then** there is no `PROC` line and the
   processes are not listed by the service at all.

### Edge Cases

- A file name may contain spaces or commas. The separator and the repeat mark cannot occur in a
  Windows file name, so the line stays unambiguous.
- Some Windows processes have no file behind them (for example `System`, `Registry`); they are
  listed under the name Windows gives them.
- If the list cannot be read, the line says `n/a`, and the other lines are unaffected.
- A process that starts and ends between two samples is not seen.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Each sample MUST end with one line, after `dGPU`:
  `PROC count=<number of processes> names=<list>`.
- **FR-002**: The list MUST cover all running processes, including services and those of other users,
  by file name without path. The idle pseudo-process is not listed.
- **FR-003**: Entries MUST be separated by `|`. Each file name MUST appear once, ignoring case; a name
  shared by N > 1 processes is written `name*N`.
- **FR-004**: Entries MUST be sorted by name, ignoring case, so that the same set of processes always
  gives the same text.
- **FR-005**: `Diagnostics:Indicators:Processes` MUST switch the line on and off, and be on by default.
  When off, the processes MUST NOT be queried. A settings file without it is valid.
- **FR-006**: If the list cannot be read, the line MUST be `PROC count=n/a names=n/a`.
- **FR-007**: The line MUST be on disk like the other lines. It is last, so that the sensor readings
  are already saved when the list is read.

## Success Criteria *(mandatory)*

- **SC-001**: `count` agrees with Task Manager's process count, allowing for processes that start or
  end in between.
- **SC-002**: A program started by the owner appears in the next sample.

## Assumptions

- The full list is logged in every sample, not only the changes, so that any single line is complete.
- Only names are logged: no process IDs, resource use, paths or command lines.
- At about 260 processes and 90 distinct names, as measured on this machine, the line is about
  1.5 KB, or about 400 KB of log per hour. That is acceptable; the number of retained files is
  unchanged.
