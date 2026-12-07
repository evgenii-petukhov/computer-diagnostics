namespace ComputerDiagnostics.Worker.Logging
{
    public static class StartupFailureLog
    {
        /// <summary>Records why the service did not start, without deleting any log file.</summary>
        public static void Write(string directory, IEnumerable<string> errors)
        {
            using var logger = LogSetup.CreateLogger(directory, retainedFileCount: null);

            foreach (var error in errors)
            {
                logger.Fatal("Service not started, invalid settings: {Error}", error);
            }
        }
    }
}
