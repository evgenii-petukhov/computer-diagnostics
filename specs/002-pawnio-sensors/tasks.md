# Tasks: Missing Readings

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. Commit only after the owner approves.

## Phase 1: New lines (US2, US3, and the code for US1) - no driver needed

- [ ] T001 Add the switches from `data-model.md` to `ComputerDiagnostics.Worker/Options/IndicatorOptions.cs` and `appsettings.json`
- [ ] T002 Extend `HardwareKind`, `SensorKind` and `LibreHardwareReader` in `ComputerDiagnostics.Worker/Hardware/`
- [ ] T003 [P] Add `IDriveTemperatureReader` and its implementation in `ComputerDiagnostics.Worker/Hardware/`
- [ ] T004 Add `CpuCoreCollector`, `MemoryUsageCollector` and `DriveTemperatureCollector` in `ComputerDiagnostics.Worker/Collectors/` and register them in `Program.cs`
- [ ] T005 [P] Test the new collectors, including missing values and switches, in `ComputerDiagnostics.Tests/`
- [ ] T006 Test that the remaining existing lines and their order are unchanged, in `ComputerDiagnostics.Tests/WorkerTests.cs`
- [ ] T007 Log the PawnIO state in `ComputerDiagnostics.Worker/Startup/`, with a test in `ComputerDiagnostics.Tests/StartupTests.cs`
- [ ] T013 Remove `IntegratedGpuCollector`, its registration and tests, and the `IntegratedGpu` section of `appsettings.json`; keep accepting the section in settings files, with a test in `ComputerDiagnostics.Tests/OptionsTests.cs`

**Checkpoint 1**: Tests pass. A console run shows the seven lines, matching quickstart checks 1-3.
Stop for review.

## Phase 2: PawnIO (US1)

- [ ] T008 The owner installs PawnIO and runs quickstart checks 4-5
- [ ] T009 [US1] List the sensors with the driver (administrator), and correct the sensor names in `ComputerDiagnostics.Worker/Collectors/` and their tests
- [ ] T010 [US1] The owner runs quickstart checks 6-8

**Checkpoint 2**: Core readings have plausible values, or the reason for `n/a` is recorded. Stop
for review.

## Phase 3: Polish

- [ ] T011 Record the results in `research.md`
- [ ] T012 [P] Update `README.md` and `CLAUDE.md` (lines logged, PawnIO, new interface, hardware constraints)

**Checkpoint 3**: Documents match the service. Stop for final review.

## Dependencies

Phases in order. T004 depends on T001-T003.
