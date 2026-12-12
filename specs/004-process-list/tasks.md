# Tasks: Running Process List

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. Commit only after the owner approves.

## Phase 1: The `PROC` line (US1)

- [X] T001 Add `IProcessReader` and `WindowsProcessReader` in `ComputerDiagnostics.Worker/Hardware/`
- [X] T002 Give `Reading` an optional text value and write it in `ComputerDiagnostics.Worker/ReadingFormatter.cs`
- [X] T003 Add `ProcessCollector` in `ComputerDiagnostics.Worker/Collectors/` and the `Processes` switch in `Options/IndicatorOptions.cs` and `appsettings.json`
- [X] T004 Register both in `ComputerDiagnostics.Worker/Program.cs`, the collector last
- [X] T005 Add tests in `ComputerDiagnostics.Tests/`: exact line, grouping, sorting, switch off, `n/a`, line order

**Checkpoint 1**: Tests pass and a console run shows quickstart checks 2-3. Stop for review.

## Phase 2: Documents and installed service

- [X] T006 Update `README.md`, with the analysis commands, and `CLAUDE.md`
- [X] T007 The owner updates the installed service and runs quickstart check 4

**Checkpoint 2**: The installed log has the `PROC` line. Stop for final review.

## Dependencies

Phases in order. T003 depends on T001 and T002; T004 and T005 follow T003.
