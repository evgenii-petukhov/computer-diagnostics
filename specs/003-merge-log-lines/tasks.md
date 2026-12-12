# Tasks: One Line per Component

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. Commit only after the owner approves.

## Phase 1: Merge the lines (US1)

- [X] T001 Add `IMemoryReader` and `WindowsMemoryReader` in `ComputerDiagnostics.Worker/Hardware/`
- [X] T002 Merge, rename and delete the collectors as in `plan.md`, and update the registrations in `ComputerDiagnostics.Worker/Program.cs`, including the CPU fallback
- [X] T003 Remove `Memory:Temperature` from `ComputerDiagnostics.Worker/Options/IndicatorOptions.cs` and `appsettings.json`
- [X] T004 Remove the unused hardware kinds, `PerSampleHardwareReader` and `ISampleBoundary`
- [X] T005 Update the tests in `ComputerDiagnostics.Tests/`, including the exact lines, their order and the CPU fallback

**Checkpoint 1**: Tests pass and a console run shows quickstart checks 2-3. Stop for review.

## Phase 2: Documents and installed service

- [ ] T006 Update `README.md` and `CLAUDE.md`
- [ ] T007 The owner updates the installed service and runs quickstart checks 4-5

**Checkpoint 2**: The installed log matches the target. Stop for final review.

## Dependencies

Phases in order. T002 depends on T001; T004 and T005 follow T002.
