using ComputerDiagnostics.Worker;
using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;

namespace ComputerDiagnostics.Tests
{
    public class CollectorTests
    {
        private Mock<IHardwareReader> _hardware = null!;
        private Mock<ICounterReader> _counters = null!;
        private IndicatorOptions _indicators = null!;

        [SetUp]
        public void SetUp()
        {
            _indicators = new IndicatorOptions();
            _hardware = new Mock<IHardwareReader>();
            _hardware.Setup(reader => reader.Read(It.IsAny<HardwareKind>())).Returns([]);
            _counters = new Mock<ICounterReader>();
            _counters.Setup(reader => reader.GetInstances(It.IsAny<string>())).Returns([]);
        }

        [Test]
        public void Cpu_ReportsLoadFrequencyAndZoneTemperature()
        {
            Sensors(HardwareKind.Cpu, new SensorValue("CPU Total", SensorKind.Load, 12.4f));
            Counter("% Processor Performance", "_Total", 75);
            Counter("Processor Frequency", "_Total", 2304);
            Instances("Thermal Zone Information", "TZ00", "TZ01");
            Counter("Temperature", "TZ00", 310);
            Counter("Temperature", "TZ01", 320);

            var line = Line(new CpuCollector(_hardware.Object, _counters.Object, Switches()));

            line.Should().Be("CPU  tempZone=47C load=12.4% freqAvg=1728MHz voltage=n/a");
        }

        [Test]
        public void Cpu_WithoutSources_ReportsNotAvailable()
        {
            var line = Line(new CpuCollector(_hardware.Object, _counters.Object, Switches()));

            line.Should().Be("CPU  tempZone=n/a load=n/a freqAvg=n/a voltage=n/a");
        }

        [Test]
        public void Cpu_PrimesLoadAndFrequency()
        {
            _ = new CpuCollector(_hardware.Object, _counters.Object, Switches());

            _hardware.Verify(reader => reader.Read(HardwareKind.Cpu), Times.Once);

            _counters.Verify(
                reader => reader.Read("Processor Information", "% Processor Performance", "_Total"), Times.Once);
        }

        [Test]
        public void Cpu_WhenPrimingFails_StillStarts()
        {
            _hardware.Setup(reader => reader.Read(HardwareKind.Cpu)).Throws(new IOException());

            var create = () => new CpuCollector(_hardware.Object, _counters.Object, Switches());

            create.Should().NotThrow();
        }

        [Test]
        public void Storage_ReadsTheSystemDisk()
        {
            var drive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
            Instances("PhysicalDisk", "_Total", "1 Z:", $"0 {drive}");
            Counter("% Idle Time", $"0 {drive}", 99.2f);
            Counter("Avg. Disk sec/Transfer", $"0 {drive}", 0.00011f);
            Sensors(
                HardwareKind.Storage,
                new SensorValue("Warning Temperature", SensorKind.Temperature, 83),
                new SensorValue("Temperature", SensorKind.Temperature, 38));

            var line = Line(new StorageCollector(_hardware.Object, _counters.Object, Switches()));

            line.Should().Be("SSD  activity=0.8% responseTime=0.11ms temp=38C");
        }

        [Test]
        public void Storage_WithoutSources_ReportsNotAvailable()
        {
            var line = Line(new StorageCollector(_hardware.Object, _counters.Object, Switches()));

            line.Should().Be("SSD  activity=n/a responseTime=n/a temp=n/a");
        }

        [Test]
        public void DedicatedGpu_ReportsBothTemperatures()
        {
            Sensors(
                HardwareKind.DedicatedGpu,
                new SensorValue("GPU Core", SensorKind.Load, 3),
                new SensorValue("GPU Core", SensorKind.Temperature, 44),
                new SensorValue("GPU Hot Spot", SensorKind.Temperature, 48.1f));

            var line = Line(new DedicatedGpuCollector(_hardware.Object, Switches()));

            line.Should().Be("dGPU temp=44C hotSpot=48C");
        }

        [Test]
        public void DedicatedGpu_WithoutSensors_ReportsNotAvailable()
        {
            Line(new DedicatedGpuCollector(_hardware.Object, Switches())).Should().Be("dGPU temp=n/a hotSpot=n/a");
        }

        [Test]
        public void Memory_ReportsNotAvailable()
        {
            Line(new MemoryCollector(Switches())).Should().Be("MEM  temp=n/a");
        }

        [Test]
        public void CpuCores_ReportsTheHighestValueOfEachQuantity()
        {
            Sensors(
                HardwareKind.Cpu,
                new SensorValue("Core Max", SensorKind.Temperature, 71),
                new SensorValue("CPU Core #1 Distance to TjMax", SensorKind.Temperature, 90),
                new SensorValue("CPU Core", SensorKind.Voltage, 1.10f),
                new SensorValue("CPU Core #1", SensorKind.Voltage, 1.142f),
                new SensorValue("Bus Speed", SensorKind.Clock, 9999),
                new SensorValue("CPU Core #1", SensorKind.Clock, 4389),
                new SensorValue("CPU Core #2", SensorKind.Clock, 800),
                new SensorValue("CPU Total", SensorKind.Load, 12),
                new SensorValue("CPU Core Max", SensorKind.Load, 38));

            var line = Line(new CpuCoreCollector(_hardware.Object, Switches()));

            line.Should().Be("CPU+ maxTemp=71C maxVoltage=1.14V maxFreq=4389MHz maxLoad=38.0%");
        }

        [Test]
        public void CpuCores_WithoutSensors_ReportsNotAvailable()
        {
            var line = Line(new CpuCoreCollector(_hardware.Object, Switches()));

            line.Should().Be("CPU+ maxTemp=n/a maxVoltage=n/a maxFreq=n/a maxLoad=n/a");
        }

        [Test]
        public void CpuCores_PrimesTheLoad()
        {
            _ = new CpuCoreCollector(_hardware.Object, Switches());

            _hardware.Verify(reader => reader.Read(HardwareKind.Cpu), Times.Once);
        }

        [Test]
        public void PerSampleReader_RefreshesOncePerSample()
        {
            var reader = new PerSampleHardwareReader(_hardware.Object);

            reader.Read(HardwareKind.Cpu);
            reader.Read(HardwareKind.Cpu);
            _hardware.Verify(hardware => hardware.Read(HardwareKind.Cpu), Times.Once);

            reader.BeginSample();
            reader.Read(HardwareKind.Cpu);
            _hardware.Verify(hardware => hardware.Read(HardwareKind.Cpu), Times.Exactly(2));
        }

        [Test]
        public void PerSampleReader_DoesNotKeepAFailedRead()
        {
            _hardware.SetupSequence(hardware => hardware.Read(HardwareKind.Cpu))
                .Throws(new IOException())
                .Returns([new SensorValue("CPU Total", SensorKind.Load, 5)]);
            var reader = new PerSampleHardwareReader(_hardware.Object);

            var first = () => reader.Read(HardwareKind.Cpu);

            first.Should().Throw<IOException>();
            reader.Read(HardwareKind.Cpu).Should().ContainSingle();
        }

        [Test]
        public void CpuCores_WhenPrimingFails_StillStarts()
        {
            _hardware.Setup(reader => reader.Read(HardwareKind.Cpu)).Throws(new IOException());

            var create = () => new CpuCoreCollector(_hardware.Object, Switches());

            create.Should().NotThrow();
        }

        [Test]
        public void MemoryUsage_ReportsLoadAndTheHottestModule()
        {
            Sensors(
                HardwareKind.Memory,
                new SensorValue("Memory", SensorKind.Load, 48.94f),
                new SensorValue("DIMM #0", SensorKind.Temperature, 41),
                new SensorValue("DIMM #1", SensorKind.Temperature, 43),
                new SensorValue("Thermal Sensor High Limit", SensorKind.Temperature, 85));

            var line = Line(new MemoryUsageCollector(_hardware.Object, Switches()));

            line.Should().Be("MEM+ load=48.9% temp=43C");
        }

        [Test]
        public void MemoryUsage_WithoutSensors_ReportsNotAvailable()
        {
            Line(new MemoryUsageCollector(_hardware.Object, Switches())).Should().Be("MEM+ load=n/a temp=n/a");
        }

        [Test]
        public void DriveTemperature_ReadsTheSystemDrive()
        {
            var drive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
            Instances("PhysicalDisk", "_Total", "0 Z:", $"1 {drive}");
            var drives = new Mock<IDriveTemperatureReader>();
            drives.Setup(reader => reader.Read(1)).Returns(44);

            var line = Line(new DriveTemperatureCollector(drives.Object, _counters.Object, Switches()));

            line.Should().Be("SSD+ temp=44C");
        }

        [Test]
        public void DriveTemperature_WithoutASystemDisk_ReportsNotAvailable()
        {
            var drives = new Mock<IDriveTemperatureReader>();

            var line = Line(new DriveTemperatureCollector(drives.Object, _counters.Object, Switches()));

            line.Should().Be("SSD+ temp=n/a");
            drives.Invocations.Should().BeEmpty();
        }

        [TestCase(44, 1, 44f)]
        [TestCase(44, 0, null)]
        [TestCase(short.MinValue, 1, null)]
        public void DriveTemperature_ParsesTheWindowsDescriptor(short celsius, short count, float? expected)
        {
            var descriptor = new byte[40];
            BitConverter.TryWriteBytes(descriptor.AsSpan(12), count);
            BitConverter.TryWriteBytes(descriptor.AsSpan(26), celsius);

            WindowsDriveTemperatureReader.Parse(descriptor).Should().Be(expected);
        }

        [Test]
        public void DriveTemperature_IgnoresAShortDescriptor()
        {
            WindowsDriveTemperatureReader.Parse(new byte[24]).Should().BeNull();
        }

        private IOptions<DiagnosticsOptions> Switches() =>
            Options.Create(new DiagnosticsOptions { Indicators = _indicators });

        private static string Line(IDataCollector collector) =>
            ReadingFormatter.Format(collector.Component, collector.Collect());

        private void Sensors(HardwareKind kind, params SensorValue[] sensors) =>
            _hardware.Setup(reader => reader.Read(kind)).Returns(sensors);

        private void Instances(string category, params string[] instances) =>
            _counters.Setup(reader => reader.GetInstances(category)).Returns(instances);

        private void Counter(string counter, string instance, float value) =>
            _counters.Setup(reader => reader.Read(It.IsAny<string>(), counter, instance)).Returns(value);
    }
}
