# Tasks: CPU Fallback Without Core Readings

**Input**: [spec.md](spec.md), [plan.md](plan.md), [contracts/](contracts/)

Start only after the spec and plan are approved. One phase: the change is small.

## Phase 1: The fallback (US1)

- [X] T001 Change `ComputerDiagnostics.Worker/Collectors/CpuCollector.cs` as in the plan
- [X] T002 Update `ComputerDiagnostics.Tests/CollectorTests.cs`: fallback with a silent driver, driver layout with one core reading, 0 as `n/a`, layout kept after start, priming
- [X] T003 Update `README.md` and `CLAUDE.md`
- [X] T004 The owner installs in the virtual machine and on the own machine, and compares the `CPU` line

**Checkpoint**: Tests pass. Stop for review before T004, and again after it.
