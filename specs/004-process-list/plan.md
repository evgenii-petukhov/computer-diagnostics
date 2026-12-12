# Implementation Plan: Running Process List

**Branch**: `004-process-list` | **Spec**: [spec.md](spec.md)

## Summary

Add one collector for the `PROC` line, registered last, fed by a Windows process snapshot.

## Technical Context

As in [002](../002-pawnio-sensors/plan.md): .NET 10 Windows service, Serilog, NUnit, Moq,
FluentAssertions 7. No new packages.

## Constitution Check

| Principle | Result |
|-----------|--------|
| Spec first | Spec before code; owner approval needed |
| Evidence survives a crash | One flushed line, after the sensor lines |
| Honest readings | A list that cannot be read is `n/a` |
| Small footprint | One snapshot per sample, no process is opened; nothing when switched off |
| Testable without hardware | The snapshot sits behind an interface |

The constitution forbids the laptop's maker or model in the repository. Real process names can reveal
it, so examples and recorded results use generic names only, never captured lists.

## Changes

**Hardware** (`ComputerDiagnostics.Worker/Hardware/`): add `IProcessReader` and
`WindowsProcessReader` (see [research.md](research.md)).

**Collectors**: add `ProcessCollector` (component `PROC`): counts, groups, sorts and joins the names.
`Reading` gets an optional text value for the list, and `ReadingFormatter` writes it as is.

**Settings**: add `IndicatorOptions.Processes` (default true) and the same in `appsettings.json`.

**Program.cs**: register the reader, and the collector after `DedicatedGpuCollector`.

`Worker` and logging are unchanged.

**Documents**: `README.md` (including how to analyse the line) and `CLAUDE.md`.

See [data-model.md](data-model.md), [contracts/log-format.md](contracts/log-format.md) and
[quickstart.md](quickstart.md).
