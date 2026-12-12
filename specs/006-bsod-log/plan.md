# Implementation Plan: Permanent BSOD Log

**Branch**: `006-bsod-log` | **Spec**: [spec.md](spec.md)

## Summary

Before the logger opens, keep in memory the last minutes of each earlier session found in the hourly
files. Then, at start and five minutes later, add to `bsod.log` every crash that is not in it.

## Technical Context

As in [002](../002-pawnio-sensors/plan.md): .NET 10 Windows service, Serilog, NUnit, Moq,
FluentAssertions 7. No new packages.

## Constitution Check

| Principle | Result |
|-----------|--------|
| Spec first | Spec before code; owner approval needed |
| Evidence survives a crash | The entry is flushed to disk; sampling is unchanged |
| Honest readings | Lines are copied unchanged; a missing history is stated, not filled |
| Small footprint | Work only at start and once five minutes later; nothing when switched off |
| Testable without hardware | Events come through `IEventLogReader`; files through a temporary folder |

## Changes

**New folder `ComputerDiagnostics.Worker/Crashes/`**:

- `CrashFinder`: from boot and crash events, the list of crashes with their session bounds.
- `CapturedLines`: the lines read before the logger opens, or why they could not be read.
- `HourlyLogReader`: for given session bounds, the lines of the last N minutes, from
  `diagnostics-*.log`.
- `BsodLog`: the identifiers present, and appending entries by writing a temporary file, flushing it
  to disk and replacing `bsod.log` with it.
- `BsodRecorder` (`BackgroundService`): holds the captured lines, records at start and again after
  five minutes.

**Settings**: add `BsodLogOptions` (`Enabled`, `Minutes`) to `DiagnosticsOptions` and
`appsettings.json`, with the range check in `SettingsValidator`.

**Program.cs**: capture the lines before `LogSetup.CreateLogger`, and register `BsodRecorder` after
`StartupReport`. A failed capture is logged once the logger exists, and no entry is written.

`Worker`, `StartupReport` and the hourly log are unchanged.

**Documents**: `README.md` and `CLAUDE.md`.

## Risks

- No crash is on record on this machine, so the tests use fake events. A forced crash (quickstart
  check 3) is the only full proof; it passed in a VM, see [research.md](research.md).
- `bsod.log` grows with each crash and is never trimmed; at under 20 KB per crash this is accepted.

See [research.md](research.md), [data-model.md](data-model.md),
[contracts/log-format.md](contracts/log-format.md) and [quickstart.md](quickstart.md).
