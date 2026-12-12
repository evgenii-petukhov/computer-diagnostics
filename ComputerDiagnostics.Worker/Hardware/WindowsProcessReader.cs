using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>Takes a Tool Help snapshot, which opens none of the processes.</summary>
    public sealed class WindowsProcessReader : IProcessReader
    {
        private const uint SnapshotProcesses = 2;
        private const int NoMoreFiles = 18;

        public IReadOnlyList<string>? ReadFileNames()
        {
            using var snapshot = CreateToolhelp32Snapshot(SnapshotProcesses, 0);
            var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };

            if (snapshot.IsInvalid || !Process32First(snapshot, ref entry))
            {
                return null;
            }

            var names = new List<string>();

            do
            {
                // ID 0 is the idle pseudo-process.
                if (entry.ProcessId != 0)
                {
                    names.Add(entry.FileName);
                }
            }
            while (Process32Next(snapshot, ref entry));

            // A partial list would look like processes had ended.
            return Marshal.GetLastWin32Error() == NoMoreFiles ? names : null;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint processId);

        [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32First(SafeFileHandle snapshot, ref ProcessEntry entry);

        [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool Process32Next(SafeFileHandle snapshot, ref ProcessEntry entry);

        // PROCESSENTRY32W. All fields are needed for its size.
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct ProcessEntry
        {
            public uint Size;
            public uint Usage;
            public uint ProcessId;
            public IntPtr DefaultHeapId;
            public uint ModuleId;
            public uint Threads;
            public uint ParentProcessId;
            public int BasePriority;
            public uint Flags;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string FileName;
        }
    }
}
