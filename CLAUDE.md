# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Purpose and current state

A headless Windows service (.NET 10 worker) that logs hardware readings every 15 seconds, to
diagnose unpredictable BSODs on the owner's laptop.

Two features are implemented: `specs/001-hardware-logging/` and `specs/002-pawnio-sensors/`, which
adds the `CPU+`, `MEM+` and `SSD+` lines and overrides 001 where they differ. The owner plans to
decide in a later feature which of the old and new readings stay.

## Commands

```powershell
dotnet build ComputerDiagnostics.sln
dotnet run --project ComputerDiagnostics.Worker    # console app until Ctrl+C; logs to the file, not the console
# add --Diagnostics:LogDirectory=<full path> to keep a trial run out of the real logs
dotnet test ComputerDiagnostics.sln
dotnet test --filter "FullyQualifiedName~SwitchTests"    # a single fixture or test
.\scripts\publish.ps1    # then install.ps1 or uninstall.ps1 as administrator
```

There is no linter configuration. Installed logs are in `C:\ProgramData\ComputerDiagnostics\logs`; the
installed `appsettings.json` is in `C:\Program Files\ComputerDiagnostics`, and updates keep it.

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

Details are in the `plan.md` of each spec. `Program.cs` loads and validates the settings, writes
the start entry, then runs two hosted services in order: `StartupReport` and `Worker`. The points
that shape the code:

- One `IDataCollector` per log line, not per metric. Collectors return readings; only `Worker`
  writes them. The registration order in `Program.cs` is the order of the lines.
- Hardware access sits behind `IHardwareReader` (LibreHardwareMonitor), `ICounterReader`
  (performance counters), `IDriveTemperatureReader` (Windows drive query), `IDriverStatus` (PawnIO)
  and `IEventLogReader`, so it can be replaced by mocks (NUnit, Moq, FluentAssertions 7.x).
- `PerSampleHardwareReader` refreshes each kind of hardware once per sample, because the library
  measures load since the previous refresh. `Worker` marks each sample through `ISampleBoundary`.
- `Worker` writes one line per component and each line must be on the physical disk before the
  next component is read. Serilog's default flush only reaches the Windows file cache, which a
  BSOD loses, so a `FileLifecycleHooks` stream wrapper is needed. No async or buffered sinks.
- There is one on/off switch per quantity under `Diagnostics:Indicators`, covering the old and the
  new field. A disabled one is not queried at all. Defaults are duplicated in `appsettings.json` and the options classes.
  Each collector checks its own switches, including before priming counters in its constructor. A
  test keeps the two sets of defaults identical.
- The interval is in the `Sampling` section. All sections are validated before the host starts, and
  unknown keys are errors.
- An enabled but unavailable reading is logged as `n/a`, never 0.
- LibreHardwareMonitor load and averaging counters need an earlier read, so collectors prime them;
  otherwise the first sample would show a false 0.
- A new setting needs a property in `Options/`, the same default in `appsettings.json` and, for a
  value rule, a check in `SettingsValidator`. Unknown keys in a file are rejected automatically.

## Hardware constraints

- PawnIO is optional and installed by the owner, never by the service or its scripts. Without it
  the service must still start and log everything else.
- `CPU tempZone` is the ACPI thermal zone and must not be labelled as a per-core maximum. On this
  machine it barely moves under load; `CPU+ maxTemp`, which needs PawnIO, does.
- The installed service runs as LocalSystem in session 0, so sensor behaviour seen in a
  non-elevated console run can differ.
- LibreHardwareMonitor does not see the system drive; `SSD+` reads its temperature from Windows.
- No memory module temperature is available, also with PawnIO. With the driver installed, the
  library probes the modules whenever it reads memory.
