using System.Globalization;

namespace ComputerDiagnostics.Worker.Startup
{
    /// <param name="StopCode">For example 0x000000D1.</param>
    /// <param name="Recorded">When Windows logged the crash, which is after the reboot.</param>
    public sealed record Bsod(string StopCode, DateTimeOffset Recorded);

    public sealed class PreviousBsodLookup(IEventLogReader events)
    {
        public const string ErrorReportingProvider = "Microsoft-Windows-WER-SystemErrorReporting";
        public const int ErrorReportingEventId = 1001;
        public const string KernelPowerProvider = "Microsoft-Windows-Kernel-Power";
        public const int KernelPowerEventId = 41;

        public Bsod? Find()
        {
            var reported = events.ReadNewestFirst(ErrorReportingProvider, ErrorReportingEventId)
                .Select(FromErrorReport)
                .FirstOrDefault(bsod => bsod is not null);

            var unexpectedRestart = events.ReadNewestFirst(KernelPowerProvider, KernelPowerEventId)
                .Select(FromKernelPower)
                .FirstOrDefault(bsod => bsod is not null);

            return new[] { reported, unexpectedRestart }
                .OfType<Bsod>()
                .MaxBy(bsod => bsod.Recorded);
        }

        // param1 looks like "0x000000d1 (0x..., 0x..., 0x..., 0x...)".
        internal static Bsod? FromErrorReport(EventEntry entry)
        {
            if (!entry.Data.TryGetValue("param1", out var text) || string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var code = text.Trim().Split(' ')[0];

            return code.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && uint.TryParse(code[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var value)
                    ? new Bsod(Format(value), entry.Time)
                    : new Bsod(code, entry.Time);
        }

        // BugcheckCode is decimal, and 0 for a restart that was not a BSOD, such as a power cut.
        internal static Bsod? FromKernelPower(EventEntry entry) =>
            entry.Data.TryGetValue("BugcheckCode", out var text)
            && uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            && value != 0
                ? new Bsod(Format(value), entry.Time)
                : null;

        private static string Format(uint code) => $"0x{code:X8}";
    }
}
