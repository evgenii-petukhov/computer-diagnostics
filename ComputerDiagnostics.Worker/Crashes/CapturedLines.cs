using ComputerDiagnostics.Worker.Options;

namespace ComputerDiagnostics.Worker.Crashes
{
    /// <summary>
    /// The end of each earlier session in the hourly logs. It has to be taken before the logger is
    /// created, because opening a log file deletes old ones.
    /// </summary>
    /// <param name="ByBoot">The lines, by the start of the session that followed them.</param>
    public sealed record CapturedLines(
        IReadOnlyDictionary<DateTimeOffset, IReadOnlyList<string>> ByBoot,
        string? FailureMessage = null,
        Exception? Failure = null)
    {
        private static readonly IReadOnlyDictionary<DateTimeOffset, IReadOnlyList<string>> None =
            new Dictionary<DateTimeOffset, IReadOnlyList<string>>();

        public static CapturedLines Take(CrashFinder finder, string directory, BsodLogOptions options)
        {
            if (!options.Enabled)
            {
                return new CapturedLines(None);
            }

            var failureMessage = "BSOD log: could not be updated";

            try
            {
                var restarts = finder.Restarts();
                failureMessage = "BSOD log: the hourly logs could not be read";

                return new CapturedLines(
                    HourlyLogReader.Read(directory, restarts, TimeSpan.FromMinutes(options.Minutes)));
            }
            catch (Exception exception)
            {
                return new CapturedLines(None, failureMessage, exception);
            }
        }
    }
}
