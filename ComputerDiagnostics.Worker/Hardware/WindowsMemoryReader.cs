using System.Runtime.InteropServices;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>
    /// Asks Windows. LibreHardwareMonitor would also probe the memory modules, with the sensor
    /// driver installed.
    /// </summary>
    public sealed class WindowsMemoryReader : IMemoryReader
    {
        public float? ReadUsagePercent()
        {
            var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };

            return GlobalMemoryStatusEx(ref status) && status.TotalPhysical > 0
                ? 100f * (status.TotalPhysical - status.AvailablePhysical) / status.TotalPhysical
                : null;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

        // MEMORYSTATUSEX. All fields are needed for its size.
        [StructLayout(LayoutKind.Sequential)]
        private struct MemoryStatus
        {
            public uint Length;
            public uint MemoryLoad;
            public ulong TotalPhysical;
            public ulong AvailablePhysical;
            public ulong TotalPageFile;
            public ulong AvailablePageFile;
            public ulong TotalVirtual;
            public ulong AvailableVirtual;
            public ulong AvailableExtendedVirtual;
        }
    }
}
