# Quickstart: validating Hardware Logging

Prerequisite: the service is installed. Run `scripts/publish.ps1`, then `scripts/install.ps1` in an
administrator PowerShell. `scripts/uninstall.ps1` removes it and keeps the logs.

1. Reboot without logging in for a minute, then check that new lines appear every 15 seconds.
2. Search the log for `SERVICE STARTED` and check the previous BSOD line that follows.
3. Compare the values with HWMonitor at idle and under load, including whether `tempZone` follows
   the CPU temperature.
4. Check whether SSD temperature has a value, and update the risks in [research.md](research.md).
5. Switch one indicator off, restart the service and check that it is gone from the log.
   Then set the interval to 0, restart, and check that the service does not start, logs the reason
   and keeps the earlier log files.
6. Force a power-off, boot and check that the last line is intact and recent.
7. After the service has logged in several different hours, check that there are never more than
   two files.

The expected line format is in [contracts/log-format.md](contracts/log-format.md).
