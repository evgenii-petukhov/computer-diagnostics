using ComputerDiagnostics.Worker.Hardware;

namespace ComputerDiagnostics.Worker.Collectors
{
    internal static class SystemDisk
    {
        public const string Category = "PhysicalDisk";

        /// <summary>
        /// The counter instance of the disk that holds Windows, named like "0 C:", or null. Using
        /// it keeps other drives out.
        /// </summary>
        public static string? Find(ICounterReader counters)
        {
            var systemDrive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');

            return counters.GetInstances(Category)
                .FirstOrDefault(instance => instance.Split(' ').Contains(systemDrive, StringComparer.OrdinalIgnoreCase));
        }
    }
}
