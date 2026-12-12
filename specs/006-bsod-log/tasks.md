# Tasks: Permanent BSOD Log

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. Commit only after the owner approves.

## Phase 1: The BSOD log (US1)

- [X] T001 Add `BsodLogOptions` in `Options/`, its defaults in `appsettings.json` and the range check in `SettingsValidator`
- [X] T002 Add `CrashFinder` in `ComputerDiagnostics.Worker/Crashes/`
- [X] T003 Add `HourlyLogReader` and `BsodLog` in `ComputerDiagnostics.Worker/Crashes/`
- [X] T004 Add `BsodRecorder` and wire it in `Program.cs`, capturing the lines before the logger is created
- [X] T005 Add tests in `ComputerDiagnostics.Tests/`: sessions from events, both sources giving one crash, late code, lines limited to the session and minutes, two hourly files, no lines, repeated starts, unreadable files, switch off, settings range, capture before old files are deleted

**Checkpoint 1**: Tests pass and a console run shows quickstart check 2's first part. Stop for review.

## Phase 2: Documents and installed service

- [X] T006 Update `README.md` and `CLAUDE.md`
- [X] T007 The owner updates the installed service and runs quickstart check 2, and check 3 if wanted

**Checkpoint 2**: The installed service runs without errors. Stop for final review.

## Dependencies

Phases in order. T002 to T004 depend on T001; T004 follows T002 and T003.
