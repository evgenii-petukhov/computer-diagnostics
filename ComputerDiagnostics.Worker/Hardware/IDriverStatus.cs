namespace ComputerDiagnostics.Worker.Hardware
{
    public interface IDriverStatus
    {
        /// <summary>The version of the installed sensor driver, or null if it is not installed.</summary>
        Version? InstalledVersion { get; }
    }
}
