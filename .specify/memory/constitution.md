# Computer Diagnostics Constitution

## Core Principles

### I. Spec First

Behaviour is changed in the specification first. Implementation starts only after the owner has
approved it.

### II. Evidence Survives a Crash

A recorded reading MUST be on the physical disk before the next component is read. No buffering,
batching or asynchronous logging of readings.

### III. Honest Readings

An unavailable value is logged as `n/a`, never as 0. A substitute value is labelled as what it is,
never as the value it stands in for.

### IV. Small Footprint on the Diagnosed Machine

No third-party kernel driver unless the owner decides otherwise. A switched-off indicator is not
queried at all.

### V. Testable Without Hardware

Collectors return data and do not write logs. Hardware access sits behind interfaces so that
collectors can be tested with fakes.

## Constraints

- .NET worker running as a Windows service, with Serilog for logging.
- Do not mention the maker or model of the owner's laptop anywhere in the repository.

## Governance

This constitution takes precedence over plans and tasks. Amendments need the owner's approval and
a version bump.

**Version**: 1.0.0 | **Ratified**: 2026-12-07 | **Last Amended**: 2026-12-07
