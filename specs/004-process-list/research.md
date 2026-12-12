# Research: Running Process List

## How to list the processes

**Decision**: the Windows Tool Help snapshot (`CreateToolhelp32Snapshot`, `Process32First`,
`Process32Next`). It gives each process's file name with its extension, for all processes, without
opening any of them.

**Rejected**:

- `System.Diagnostics.Process.GetProcesses()`: drops the `.exe` extension, and builds an object per
  process.
- WMI `Win32_Process`: much slower, and depends on the WMI service on a machine that may be failing.

## Format

**Decision**: `|` between entries and `*N` for repeats. Neither character is allowed in a Windows
file name. Commas, semicolons and spaces are allowed, so they cannot separate.

**Decision**: group repeats. Measured on this machine: 257 processes, 93 distinct names; 1.5 KB
grouped against 3.7 KB with every instance.

**Rejected**: logging only the changes since the previous sample. It is smaller, but the state before
a crash would have to be rebuilt from earlier lines, possibly from a deleted file.

## Acceptance results (2026-12-12)

- Tests: 78 passed.
- Console run, not elevated: `count` equalled the number `Get-Process` reported (272); a program
  started during the run appeared in the next sample; the line was about 1.7 KB.
- Installed service: the owner ran the quickstart checks and they passed. The log had `PROC` lines of
  about 1.7 KB and no errors or warnings.
