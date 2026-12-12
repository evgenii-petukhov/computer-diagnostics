# Research: Permanent BSOD Log

## The suggested approach

Checking at each start and copying the entries then is the right place: it needs nothing to happen
during the crash. Four points need correcting.

| Point | Finding | Consequence |
|-------|---------|-------------|
| "Check if a BSOD occurred in the last run (already implemented)" | Not implemented. `PreviousBsodLookup` returns the newest crash Windows has ever recorded, so every later start reports it again | Crashes have to be assigned to a Windows session |
| "The most recent log entries" | By the time of the check, the newest lines belong to the new session | Only lines older than the restart, and newer than the one before it, are taken |
| Hourly files are deleted | Old files are deleted when the logger opens a file, which the `SERVICE STARTED` entry does. With `RetainedFileCount` 1 that removes the crash file at once | The lines are read before the logger is created |
| The stop code may be late | `Kernel-Power` 41 is written early in a boot but can carry code 0; the error report (event 1001) is written after boot, possibly after the service has started | A second check after five minutes |

## Sessions

`Microsoft-Windows-Kernel-General` event 12 marks each full boot and carries `StartTime`. A crash
belongs to the boot during which its events were recorded: it is the first such event with a
non-zero code between one boot and the next. `Kernel-Power` 41 is preferred; event 1001 is used if
41 has code 0. This gives one crash per boot even though two sources report it.

With fast startup, a shutdown and power-on continues the same kernel session and logs no event 12.
The restart after a BSOD is always a full boot.

## Avoiding duplicates

Each entry's header carries the boot time in UTC as its identifier. A crash whose identifier is
already in `bsod.log` is skipped. The identifier does not depend on how often the service started,
on which of the two events supplied the code, or on the time zone.

Remembering "already handled" in a separate state file was rejected: it can disagree with the log.

## Alternatives rejected

- Copying entries continuously or at shutdown: a BSOD gives no chance to run code.
- Keeping more hourly files: they are deleted eventually, and crashes drown in normal samples.
- Using only the last shutdown event (6008): it does not say that there was a BSOD.

## Verified on this machine (2026-12-12)

- The System log is readable and holds event 12 for every boot, with `StartTime`.
- It holds no event 41 or 1001 for the period it covers (from 2026-12-05), so the timing of the crash
  events could not be observed. The description above is from Windows' documented behaviour.
- A sample is about 2 KB.
- An event older than the oldest event 12 still in the log cannot be assigned to a session and is
  ignored.

## Verified with a forced crash (2026-12-12)

In a Hyper-V VM with the service installed, `notmyfaultc64.exe crash 1`:

- Event 12 and `Kernel-Power` 41 with the stop code were recorded as described above, 41 one second
  after the boot time.
- Event 1001 was recorded 9 seconds after the boot time, about when the service started, so it can
  be late for the first check.
- `bsod.log` got one entry, `0x000000D1`, with 48 lines ending 10 seconds before the restart, and no
  line of the new session. Restarting the service did not change it.
