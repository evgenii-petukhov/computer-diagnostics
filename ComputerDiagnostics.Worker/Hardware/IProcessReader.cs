namespace ComputerDiagnostics.Worker.Hardware
{
    public interface IProcessReader
    {
        /// <summary>
        /// The file name of each running process, one entry per process, or null if they cannot be
        /// listed.
        /// </summary>
        IReadOnlyList<string>? ReadFileNames();
    }
}
