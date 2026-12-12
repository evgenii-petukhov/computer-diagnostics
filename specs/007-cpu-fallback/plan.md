# Implementation Plan: CPU Fallback Without Core Readings

**Branch**: `007-cpu-fallback` | **Spec**: [spec.md](spec.md)

## Summary

`CpuCollector` already chooses its layout once, at start. The choice also has to depend on what the
driver actually reads.

## Technical Context

As in [002](../002-pawnio-sensors/plan.md). No new packages or settings.

## Constitution Check

| Principle | Result |
|-----------|--------|
| Spec first | Spec before code; owner approval needed |
| Honest readings | An unmeasured 0 becomes `n/a`; fallback values keep their own names |
| Small footprint | No extra hardware read: the start already reads the processor once |
| Testable without hardware | Covered with the existing fakes |

## Changes

**Collectors**, `CpuCollector` only:

- Use the read made at start, which now happens whenever the driver is installed or `Utilization` is
  on, to see whether there is a core temperature, voltage or frequency above 0. These are looked at
  whatever the switches say, as they come with the same read.
- Prime the frequency counter after that choice, so that it is primed for the fallback.
- Treat a core temperature, voltage or frequency of 0 or less as not available.

**Documents**: `README.md` and `CLAUDE.md`.

## Decision for the owner

The layout is chosen at start, as today, so that all lines of a run have the same fields. The risk:
if a working driver gave nothing on that one read, the run would have no `maxTemp`. Choosing per
sample would avoid that, but lines would change fields, and `freqAvg` would be an average over an
uneven time.

See [contracts/log-format.md](contracts/log-format.md) and [tasks.md](tasks.md).
