using LibreHardwareMonitor.Hardware;

namespace ComputerDiagnostics.Worker.Hardware
{
    /// <summary>The only code that touches LibreHardwareMonitor.</summary>
    public sealed class LibreHardwareReader : IHardwareReader, IDisposable
    {
        // One session per kind, opened on first use, so unused hardware is never accessed.
        private readonly Dictionary<HardwareKind, Computer> _computers = [];

        public IReadOnlyList<SensorValue> Read(HardwareKind kind)
        {
            var values = new List<SensorValue>();

            foreach (var hardware in Open(kind).Hardware.Where(hardware => Matches(hardware, kind)))
            {
                Collect(hardware, values);
            }

            return values;
        }

        public void Dispose()
        {
            foreach (var computer in _computers.Values)
            {
                computer.Close();
            }

            _computers.Clear();
        }

        private Computer Open(HardwareKind kind)
        {
            if (_computers.TryGetValue(kind, out var existing))
            {
                return existing;
            }

            var computer = new Computer
            {
                IsCpuEnabled = kind == HardwareKind.Cpu,
                IsMemoryEnabled = kind == HardwareKind.Memory,
                IsStorageEnabled = kind == HardwareKind.Storage,
                IsGpuEnabled = kind == HardwareKind.DedicatedGpu,
            };
            computer.Open();
            _computers.Add(kind, computer);

            return computer;
        }

        private static bool Matches(IHardware hardware, HardwareKind kind) => kind switch
        {
            HardwareKind.Cpu => hardware.HardwareType == HardwareType.Cpu,
            // Virtual memory reports the committed figure under the same sensor names.
            HardwareKind.Memory => hardware.HardwareType == HardwareType.Memory
                && hardware.Identifier.ToString() != "/vram",
            HardwareKind.Storage => hardware.HardwareType == HardwareType.Storage,
            HardwareKind.DedicatedGpu => hardware.HardwareType is HardwareType.GpuNvidia or HardwareType.GpuAmd,
            _ => false,
        };

        private static void Collect(IHardware hardware, List<SensorValue> values)
        {
            hardware.Update();

            foreach (var sensor in hardware.Sensors)
            {
                if (ToKind(sensor.SensorType) is { } sensorKind)
                {
                    values.Add(new SensorValue(sensor.Name, sensorKind, sensor.Value));
                }
            }

            foreach (var subHardware in hardware.SubHardware)
            {
                Collect(subHardware, values);
            }
        }

        private static SensorKind? ToKind(SensorType type) => type switch
        {
            SensorType.Load => SensorKind.Load,
            SensorType.Temperature => SensorKind.Temperature,
            SensorType.Voltage => SensorKind.Voltage,
            SensorType.Clock => SensorKind.Clock,
            _ => null,
        };
    }
}
