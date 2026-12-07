# Tasks: Hardware Logging

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. The owner reviews the changes. Commit only after the owner approves, and start the next
phase only after that.

## Phase 1: Setup

- [X] T001 Add the NuGet packages and Windows service hosting in `ComputerDiagnostics.Worker/ComputerDiagnostics.Worker.csproj` and `Program.cs`
- [X] T002 Create the NUnit project `ComputerDiagnostics.Tests/` with Moq and FluentAssertions 7.x, and add it to `ComputerDiagnostics.sln`

**Checkpoint 1**: The solution builds without warnings and `dotnet test` runs. Stop for review.

## Phase 2: Foundational

- [X] T003 Add `SamplingOptions` and `DiagnosticsOptions` in `ComputerDiagnostics.Worker/Options/`, add the `Sampling` and `Diagnostics` sections to `appsettings.json`, remove the `Logging` sections, and bind and validate in `Program.cs` per the rules in `data-model.md` (`SamplingOptions.IntervalSeconds`, `DiagnosticsOptions.RetainedFileCount`, `DiagnosticsOptions.LogDirectory`, `DiagnosticsOptions.Indicators`)
- [X] T004 Test that `appsettings.json` and the class defaults match, and that each validation rule rejects bad values, in `ComputerDiagnostics.Tests/OptionsTests.cs`
- [X] T005 [P] Configure Serilog with hourly rolling, retention and the flush-to-disk hook in `ComputerDiagnostics.Worker/Logging/`
- [X] T006 On invalid settings, log the offending setting to the default log folder without deleting any file and exit with a non-zero code, in `ComputerDiagnostics.Worker/Program.cs` and `Logging/`, with tests in `ComputerDiagnostics.Tests/LoggingTests.cs` (depends on T003 and T005)
- [X] T007 Test rolling, retention and flushing in `ComputerDiagnostics.Tests/LoggingTests.cs`

**Checkpoint 2**: Tests pass. A console run writes to the log folder, and an invalid setting stops
it with the reason logged. Stop for review.

## Phase 3: User Story 1 - Readings before a crash (P1, MVP)

**Independent Test**: Run the service, force a power-off and inspect the log.

- [X] T008 [US1] Add `IHardwareReader` and `ICounterReader` with implementations in `ComputerDiagnostics.Worker/Hardware/`
- [X] T009 [US1] Add `IDataCollector`, `Reading` and the five collectors in `ComputerDiagnostics.Worker/Collectors/`
- [X] T010 [P] [US1] Test the collectors with mocked readers, including missing values, in `ComputerDiagnostics.Tests/CollectorTests.cs`
- [X] T011 [US1] Implement the sampling loop in `ComputerDiagnostics.Worker/Worker.cs`
- [X] T012 [P] [US1] Test that a failing collector does not stop the others, in `ComputerDiagnostics.Tests/WorkerTests.cs`
- [X] T013 [US1] Add publish, install and uninstall scripts (publish a Release build, install under `Program Files`, auto start, limited restarts on failure so that invalid settings do not loop) in `scripts/`

**Checkpoint 3**: Tests pass. A console run logs a line per component every interval. The owner
tries the publish and install scripts, which need admin rights. Stop for review.

## Phase 4: User Story 2 - Service starts and last crash code (P2)

**Independent Test**: Restart the service and search the log.

- [ ] T014 [US2] Write the start entry and startup report in `ComputerDiagnostics.Worker/Startup/`
- [ ] T015 [US2] Add `IEventLogReader` with its implementation and read the previous BSOD stop code through it, in `ComputerDiagnostics.Worker/Startup/`
- [ ] T016 [P] [US2] Test the startup output and BSOD lookup with a mocked `IEventLogReader`, including the fallback and an unreadable event log, in `ComputerDiagnostics.Tests/StartupTests.cs`

**Checkpoint 4**: Tests pass. A console run logs the start entry, startup report and previous BSOD
line. Stop for review.

## Phase 5: User Story 3 - Indicator switches (P3)

**Independent Test**: Switch an indicator off, restart and inspect the log.

- [ ] T017 [US3] Honour the switches in `ComputerDiagnostics.Worker/Collectors/` and the startup report
- [ ] T018 [P] [US3] Test that switched-off indicators are neither queried nor returned, in `ComputerDiagnostics.Tests/CollectorTests.cs`

**Checkpoint 5**: Tests pass. A switched-off indicator is absent from a console run. Stop for review.

## Phase 6: Polish

- [ ] T019 Run [quickstart.md](quickstart.md) on the laptop and record the results in `research.md`
- [ ] T020 [P] Update `CLAUDE.md` with the test commands and the built architecture

**Checkpoint 6**: Quickstart results are recorded and `CLAUDE.md` is current. Stop for final review.

## Dependencies

Setup, then Foundational, then the user stories in priority order, then Polish.
