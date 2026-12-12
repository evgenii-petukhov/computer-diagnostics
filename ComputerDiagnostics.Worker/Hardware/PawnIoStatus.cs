using LibreHardwareMonitor.PawnIo;

namespace ComputerDiagnostics.Worker.Hardware
{
    public sealed class PawnIoStatus : IDriverStatus
    {
        public Version? InstalledVersion => PawnIo.IsInstalled ? PawnIo.Version : null;
    }
}
