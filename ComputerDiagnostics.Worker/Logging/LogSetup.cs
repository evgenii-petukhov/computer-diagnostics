using System.Globalization;
using Serilog;

namespace ComputerDiagnostics.Worker.Logging
{
    public static class LogSetup
    {
        private const string OutputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}";

        public static string DefaultDirectory { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "ComputerDiagnostics",
            "logs");

        /// <param name="directory">Folder for the hourly log files.</param>
        /// <param name="retainedFileCount">Files to keep, or null to delete none.</param>
        public static Serilog.Core.Logger CreateLogger(string directory, int? retainedFileCount) =>
            new LoggerConfiguration()
                .WriteTo.File(
                    Path.Combine(directory, "diagnostics-.log"),
                    outputTemplate: OutputTemplate,
                    formatProvider: CultureInfo.InvariantCulture,
                    rollingInterval: RollingInterval.Hour,
                    retainedFileCountLimit: retainedFileCount,
                    // A size limit would hide the file stream from the hooks.
                    fileSizeLimitBytes: null,
                    hooks: new FlushToDiskHooks())
                .CreateLogger();
    }
}
