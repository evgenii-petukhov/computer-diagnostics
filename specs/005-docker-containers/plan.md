# Implementation Plan: Running Docker Containers

**Branch**: `005-docker-containers` | **Spec**: [spec.md](spec.md)

## Summary

Add one collector for the `DOCK` line, registered last, fed by a request to the Docker engine.

## Technical Context

As in [002](../002-pawnio-sensors/plan.md): .NET 10 Windows service, Serilog, NUnit, Moq,
FluentAssertions 7. No new packages.

## Constitution Check

| Principle | Result |
|-----------|--------|
| Spec first | Spec before code; owner approval needed |
| Evidence survives a crash | One flushed line, after all other lines |
| Honest readings | A Docker that cannot be asked is `n/a`, never `count=0` |
| Small footprint | One pipe request per sample, no process is started; nothing when switched off |
| Testable without hardware | The query sits behind an interface |

## Changes

**Hardware** (`ComputerDiagnostics.Worker/Hardware/`): add `IContainerReader` and
`DockerContainerReader` (see [research.md](research.md)).

**Collectors**: add `ContainerCollector` (component `DOCK`), which counts, sorts and joins the
entries.

**Settings**: add `IndicatorOptions.DockerContainers` (default true) and the same in
`appsettings.json`.

**Program.cs**: register the reader, and the collector after `ProcessCollector`.

`Worker` and logging are unchanged.

**Documents**: `README.md` and `CLAUDE.md`.

## Risks

- A console run uses the owner's account, so it cannot show that the service's account may connect to
  Docker. Phase 2 ends with an installed check.
- Docker is not running on this machine at present; the owner has to start it for the checks.

See [data-model.md](data-model.md), [contracts/log-format.md](contracts/log-format.md) and
[quickstart.md](quickstart.md).
