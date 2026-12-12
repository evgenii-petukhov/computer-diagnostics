using System.Globalization;
using ComputerDiagnostics.Worker.Startup;

namespace ComputerDiagnostics.Worker.Crashes
{
    /// <param name="PreviousBoot">Start of the session before, or null if the event log no longer has it.</param>
    /// <param name="Boot">Start of the Windows session that followed.</param>
    public sealed record Restart(DateTimeOffset? PreviousBoot, DateTimeOffset Boot);

    /// <param name="Restart">The restart that followed the crash.</param>
    /// <param name="Recorded">When Windows logged the crash, which is after the reboot.</param>
    public sealed record Crash(Restart Restart, string StopCode, DateTimeOffset Recorded);

    /// <summary>Assigns the crash events of Windows to the sessions that they ended.</summary>
    public sealed class CrashFinder(IEventLogReader events)
    {
        public const string BootProvider = "Microsoft-Windows-Kernel-General";
        public const int BootEventId = 12;

        /// <summary>Every full boot that the event log still has, oldest first.</summary>
        public IReadOnlyList<Restart> Restarts()
        {
            var boots = events.ReadNewestFirst(BootProvider, BootEventId)
                .Select(BootTime)
                .Order()
                .ToList();

            return [.. boots.Select((boot, index) => new Restart(index == 0 ? null : boots[index - 1], boot))];
        }

        /// <summary>At most one crash for each restart, oldest first.</summary>
        public IReadOnlyList<Crash> Find()
        {
            var restarts = Restarts();
            var kernelPower = Read(
                PreviousBsodLookup.KernelPowerProvider,
                PreviousBsodLookup.KernelPowerEventId,
                PreviousBsodLookup.FromKernelPower);
            var errorReports = Read(
                PreviousBsodLookup.ErrorReportingProvider,
                PreviousBsodLookup.ErrorReportingEventId,
                PreviousBsodLookup.FromErrorReport);
            var crashes = new List<Crash>();

            for (var index = 0; index < restarts.Count; index++)
            {
                var from = restarts[index].Boot;
                var to = index + 1 < restarts.Count ? restarts[index + 1].Boot : DateTimeOffset.MaxValue;
                bool DuringThisSession(Bsod bsod) => bsod.Recorded >= from && bsod.Recorded < to;

                var found = kernelPower.FirstOrDefault(DuringThisSession) ?? errorReports.FirstOrDefault(DuringThisSession);

                if (found is not null)
                {
                    crashes.Add(new Crash(restarts[index], found.StopCode, found.Recorded));
                }
            }

            return crashes;
        }

        private List<Bsod> Read(string provider, int eventId, Func<EventEntry, Bsod?> parse) =>
            [.. events.ReadNewestFirst(provider, eventId).Select(parse).OfType<Bsod>().OrderBy(bsod => bsod.Recorded)];

        private static DateTimeOffset BootTime(EventEntry entry) =>
            entry.Data.TryGetValue("StartTime", out var text)
            && DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)
                ? time
                : entry.Time;
    }
}
