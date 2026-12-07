# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Purpose and current state

A headless Windows service (.NET 10 worker) that logs hardware readings every 15 seconds, to
diagnose unpredictable BSODs on the owner's laptop.

Progress is tracked in `tasks.md`. What is to be built is
defined in `specs/001-hardware-logging/`.

## Commands

```powershell
dotnet build ComputerDiagnostics.sln
dotnet run --project ComputerDiagnostics.Worker    # console app until Ctrl+C; logs to the file, not the console
dotnet test ComputerDiagnostics.sln
dotnet test --filter "FullyQualifiedName~SomeTestName"    # a single test or fixture
.\scripts\publish.ps1    # then install.ps1 or uninstall.ps1 as administrator
```

There is no linter configuration.

## Spec-driven workflow

The project uses GitHub Spec Kit (`/speckit-*` skills). Principles are in
`.specify/memory/constitution.md`.

- Change the spec first, and get the owner's approval before implementing.
- Each spec gets its own branch, named like its folder under `specs/` (for example
  `001-hardware-logging`). Create it before writing the spec, and never work on `master`.
- Implement one phase of `tasks.md` at a time. Stop at its checkpoint for the owner's review, and
  commit only after approval. This also applies when running `/speckit-implement`.
- A scope change usually touches several files: `spec.md` (FR-nnn requirements), `plan.md`,
  `data-model.md` (settings), `contracts/log-format.md` (sample lines) and `tasks.md`.

## Architecture

Details are in `plan.md`. The points that shape the code:

- One `IDataCollector` per component (CPU, memory, SSD, integrated GPU, dedicated GPU), not per
  metric. Collectors return readings; only `Worker` writes them.
- Hardware access sits behind `IHardwareReader` (LibreHardwareMonitor) and
  `ICounterReader` (performance counters), and event log access behind
  `IEventLogReader`, so both can be tested with mocks (NUnit, Moq, FluentAssertions 7.x).
- `Worker` writes one line per component and each line must be on the physical disk before the
  next component is read. Serilog's default flush only reaches the Windows file cache, which a
  BSOD loses, so a `FileLifecycleHooks` stream wrapper is needed. No async or buffered sinks.
- Every indicator has an on/off switch under `Diagnostics:Indicators`. A disabled one is not
  queried at all. Defaults are duplicated in `appsettings.json` and the options classes.
- The interval is in the `Sampling` section. All sections are validated before the host starts, and
  unknown keys are errors.
- An enabled but unavailable reading is logged as `n/a`, never 0.

## Hardware constraints

- No kernel sensor driver (PawnIO is deferred by the owner's choice). CPU temperature is
  therefore the ACPI thermal zone and must not be labelled as a per-core maximum.
  On this machine the zone barely moves under load, so it says little about CPU temperature.
- The installed service runs as LocalSystem in session 0, so sensor behaviour seen in a
  non-elevated console run can differ.
