using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>
    /// The only code that queries drive properties. Windows reports the temperature also for
    /// drives that LibreHardwareMonitor does not see, without a driver.
    /// </summary>
    public sealed class WindowsDriveTemperatureReader : IDriveTemperatureReader
    {
        private const uint QueryProperty = 0x2D1400;          // IOCTL_STORAGE_QUERY_PROPERTY
        private const int TemperatureProperty = 52;           // StorageDeviceTemperatureProperty
        private const int CountOffset = 12;
        private const int FirstTemperatureOffset = 26;
        private const short NotReported = short.MinValue;
        private const uint ShareReadWrite = 3;
        private const uint OpenExisting = 3;

        public float? Read(int driveNumber)
        {
            // No access rights are requested: querying properties needs none.
            using var drive = CreateFile(
                $@"\\.\PhysicalDrive{driveNumber}", 0, ShareReadWrite, 0, OpenExisting, 0, 0);

            if (drive.IsInvalid)
            {
                return null;
            }

            // The property id, followed by the query type (standard) and no parameters.
            var query = new byte[12];
            BitConverter.TryWriteBytes(query, TemperatureProperty);
            var result = new byte[512];

            return DeviceIoControl(drive, QueryProperty, query, query.Length, result, result.Length, out var size, 0)
                ? Parse(result.AsSpan(0, size))
                : null;
        }

        /// <summary>The first sensor, which is the drive as a whole, of a temperature descriptor.</summary>
        public static float? Parse(ReadOnlySpan<byte> descriptor)
        {
            if (descriptor.Length < FirstTemperatureOffset + sizeof(short)
                || BitConverter.ToUInt16(descriptor[CountOffset..]) == 0)
            {
                return null;
            }

            var celsius = BitConverter.ToInt16(descriptor[FirstTemperatureOffset..]);

            return celsius == NotReported ? null : celsius;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern SafeFileHandle CreateFile(
            string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool DeviceIoControl(
            SafeFileHandle device, uint code, byte[] input, int inputSize,
            byte[] output, int outputSize, out int returned, nint overlapped);
    }
}
