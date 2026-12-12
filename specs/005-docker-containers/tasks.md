# Tasks: Running Docker Containers

**Input**: [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [contracts/](contracts/)

Start only after the spec and plan are approved.

**Implement one phase at a time.** At each checkpoint, stop and report what changed and how it was
verified. Commit only after the owner approves.

## Phase 1: The `DOCK` line (US1)

- [ ] T001 Add `IContainerReader` and `DockerContainerReader` in `ComputerDiagnostics.Worker/Hardware/`
- [ ] T002 Add `ContainerCollector` in `ComputerDiagnostics.Worker/Collectors/` and the `DockerContainers` switch in `Options/IndicatorOptions.cs` and `appsettings.json`
- [ ] T003 Register both in `ComputerDiagnostics.Worker/Program.cs`, the collector last
- [ ] T004 Add tests in `ComputerDiagnostics.Tests/`: exact line, sorting, empty, `n/a`, switch off, line order, the reader against a test pipe including the time limit

**Checkpoint 1**: Tests pass and a console run shows quickstart checks 2-3. Stop for review.

## Phase 2: Documents and installed service

- [ ] T005 Update `README.md`, with the analysis commands, and `CLAUDE.md`
- [ ] T006 The owner updates the installed service and runs quickstart check 4

**Checkpoint 2**: The installed log has the `DOCK` line. Stop for final review.

## Dependencies

Phases in order. T002 depends on T001; T003 and T004 follow T002.
