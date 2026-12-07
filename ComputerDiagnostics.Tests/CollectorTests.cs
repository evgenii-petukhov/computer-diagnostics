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

            line.Should().Be("CPU  load=12.4% freqAvg=1728MHz voltage=n/a tempZone=47C");
        }

        [Test]
        public void Cpu_WithoutSources_ReportsNotAvailable()
        {
            var line = Line(new CpuCollector(_hardware.Object, _counters.Object, Switches()));

            line.Should().Be("CPU  load=n/a freqAvg=n/a voltage=n/a tempZone=n/a");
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
        public void MemoryAndIntegratedGpu_ReportNotAvailable()
        {
            Line(new MemoryCollector(Switches())).Should().Be("MEM  temp=n/a");
            Line(new IntegratedGpuCollector(Switches())).Should().Be("iGPU temp=n/a");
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
