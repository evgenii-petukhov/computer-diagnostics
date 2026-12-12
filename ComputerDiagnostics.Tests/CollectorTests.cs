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
        private Mock<IDriverStatus> _driver = null!;
        private Mock<IDriveTemperatureReader> _drives = null!;
        private Mock<IMemoryReader> _memory = null!;
        private Mock<IProcessReader> _processes = null!;
        private Mock<IContainerReader> _containers = null!;
        private IndicatorOptions _indicators = null!;

        [SetUp]
        public void SetUp()
        {
            _indicators = new IndicatorOptions();
            _driver = new Mock<IDriverStatus>();
            _drives = new Mock<IDriveTemperatureReader>();
            _memory = new Mock<IMemoryReader>();
            _processes = new Mock<IProcessReader>();
            _containers = new Mock<IContainerReader>();
            _hardware = new Mock<IHardwareReader>();
            _hardware.Setup(reader => reader.Read(It.IsAny<HardwareKind>())).Returns([]);
            _counters = new Mock<ICounterReader>();
            _counters.Setup(reader => reader.GetInstances(It.IsAny<string>())).Returns([]);
        }

        [Test]
        public void Cpu_WithTheDriver_ReportsTheHighestValueOfEachQuantity()
        {
            InstallDriver();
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

            Line(Cpu()).Should().Be("CPU  maxTemp=71C maxVoltage=1.14V maxFreq=4389MHz maxLoad=38.0%");
        }

        [Test]
        public void Cpu_WithTheDriverButNoCoreReading_FallsBack()
        {
            InstallDriver();
            Sensors(
                HardwareKind.Cpu,
                new SensorValue("CPU Core #1", SensorKind.Clock, 0),
                new SensorValue("CPU Total", SensorKind.Load, 44.7f),
                new SensorValue("CPU Core Max", SensorKind.Load, 60));

            Line(Cpu()).Should().Be("CPU  tempZone=n/a load=44.7% freqAvg=n/a voltage=n/a");
        }

        [TestCase("Core Max", SensorKind.Temperature)]
        [TestCase("CPU Core", SensorKind.Voltage)]
        [TestCase("CPU Core #1", SensorKind.Clock)]
        public void Cpu_WithTheDriverAndOneCoreReading_KeepsTheCoreLayout(string name, SensorKind kind)
        {
            InstallDriver();
            Sensors(HardwareKind.Cpu, new SensorValue(name, kind, 1));

            Line(Cpu()).Should().StartWith("CPU  maxTemp=");
        }

        [Test]
        public void Cpu_WhenCoreReadingsStopLater_KeepsTheLayoutAndReportsNotAvailable()
        {
            InstallDriver();
            Sensors(HardwareKind.Cpu, new SensorValue("Core Max", SensorKind.Temperature, 71));
            var cpu = Cpu();
            Sensors(
                HardwareKind.Cpu,
                new SensorValue("Core Max", SensorKind.Temperature, 0),
                new SensorValue("CPU Core", SensorKind.Voltage, 0),
                new SensorValue("CPU Core #1", SensorKind.Clock, 0));

            Line(cpu).Should().Be("CPU  maxTemp=n/a maxVoltage=n/a maxFreq=n/a maxLoad=n/a");
        }

        [Test]
        public void Cpu_WithoutTheDriver_ReportsZoneTemperatureLoadAndFrequency()
        {
            Sensors(HardwareKind.Cpu, new SensorValue("CPU Total", SensorKind.Load, 12.4f));
            Counter("% Processor Performance", "_Total", 75);
            Counter("Processor Frequency", "_Total", 2304);
            Instances("Thermal Zone Information", "TZ00", "TZ01");
            Counter("Temperature", "TZ00", 310);
            Counter("Temperature", "TZ01", 320);

            Line(Cpu()).Should().Be("CPU  tempZone=47C load=12.4% freqAvg=1728MHz voltage=n/a");
        }

        [Test]
        public void Cpu_WithoutTheDriverOrSources_ReportsNotAvailable()
        {
            Line(Cpu()).Should().Be("CPU  tempZone=n/a load=n/a freqAvg=n/a voltage=n/a");
        }

        [Test]
        public void Cpu_WhenTheDriverStateCannotBeRead_FallsBack()
        {
            _driver.SetupGet(driver => driver.InstalledVersion).Throws(new UnauthorizedAccessException());

            Line(Cpu()).Should().StartWith("CPU  tempZone=");
        }

        [Test]
        public void Cpu_WithAWorkingDriver_PrimesTheLoadOnly()
        {
            InstallDriver();
            Sensors(HardwareKind.Cpu, new SensorValue("Core Max", SensorKind.Temperature, 40));

            _ = Cpu();

            _hardware.Verify(reader => reader.Read(HardwareKind.Cpu), Times.Once);
            _counters.Invocations.Should().BeEmpty();
        }

        [Test]
        public void Cpu_WithASilentDriver_PrimesLoadAndFrequency()
        {
            InstallDriver();

            _ = Cpu();

            _hardware.Verify(reader => reader.Read(HardwareKind.Cpu), Times.Once);
            _counters.Verify(
                reader => reader.Read("Processor Information", "% Processor Performance", "_Total"), Times.Once);
        }

        [Test]
        public void Cpu_WithoutTheDriver_PrimesLoadAndFrequency()
        {
            _ = Cpu();

            _hardware.Verify(reader => reader.Read(HardwareKind.Cpu), Times.Once);
            _counters.Verify(
                reader => reader.Read("Processor Information", "% Processor Performance", "_Total"), Times.Once);
        }

        [Test]
        public void Cpu_WhenPrimingFails_StillStarts()
        {
            _hardware.Setup(reader => reader.Read(HardwareKind.Cpu)).Throws(new IOException());

            var create = () => Cpu();

            create.Should().NotThrow();
        }

        [Test]
        public void Memory_ReportsTheUsage()
        {
            _memory.Setup(reader => reader.ReadUsagePercent()).Returns(47.42f);

            Line(new MemoryCollector(_memory.Object, Switches())).Should().Be("MEM  load=47.4%");
        }

        [Test]
        public void Memory_WithoutAValue_ReportsNotAvailable()
        {
            Line(new MemoryCollector(_memory.Object, Switches())).Should().Be("MEM  load=n/a");
        }

        [Test]
        public void Memory_ReadsARealValueFromWindows()
        {
            new WindowsMemoryReader().ReadUsagePercent().Should().BeGreaterThan(0).And.BeLessThan(100);
        }

        [Test]
        public void Processes_AreSortedAndCountedByName()
        {
            Running("System", "svchost.exe", "My Tool.exe", "chrome.exe", "Svchost.exe", "svchost.exe");

            Line(Processes()).Should().Be("PROC count=6 names=chrome.exe|My Tool.exe|Svchost.exe*3|System");
        }

        [Test]
        public void Processes_GiveTheSameTextInAnyOrder()
        {
            Running("b.exe", "a.exe", "A.exe");
            var first = Line(Processes());
            Running("A.exe", "b.exe", "a.exe");

            Line(Processes()).Should().Be(first);
        }

        [Test]
        public void Processes_WhenTheyCannotBeListed_ReportNotAvailable()
        {
            _processes.Setup(reader => reader.ReadFileNames()).Returns((IReadOnlyList<string>?)null);

            Line(Processes()).Should().Be("PROC count=n/a names=n/a");
        }

        [Test]
        public void Processes_AreReadFromWindowsAsFileNames()
        {
            var current = Path.GetFileName(Environment.ProcessPath)!;

            var names = new WindowsProcessReader().ReadFileNames();

            names.Should().ContainEquivalentOf(current).And.NotContain("[System Process]");
        }

        [Test]
        public void Containers_AreSortedByNameAndShownWithTheirImage()
        {
            Containers(new("web", "nginx:latest"), new("Cache", "redis:7"));

            Line(Docker()).Should().Be("DOCK count=2 names=Cache(redis:7)|web(nginx:latest)");
        }

        [Test]
        public void Containers_WhenNoneIsRunning_ReportZero()
        {
            Containers();

            Line(Docker()).Should().Be("DOCK count=0 names=");
        }

        [Test]
        public void Containers_WhenDockerCannotBeAsked_ReportNotAvailable()
        {
            _containers.Setup(reader => reader.ReadRunning()).Returns((IReadOnlyList<ContainerInfo>?)null);

            Line(Docker()).Should().Be("DOCK count=n/a names=n/a");
        }

        [Test]
        public void Storage_ReadsTheSystemDisk()
        {
            var drive = Path.GetPathRoot(Environment.SystemDirectory)!.TrimEnd('\\');
            Instances("PhysicalDisk", "_Total", "0 Z:", $"1 {drive}");
            Counter("% Idle Time", $"1 {drive}", 99.2f);
            Counter("Avg. Disk sec/Transfer", $"1 {drive}", 0.00011f);
            _drives.Setup(reader => reader.Read(1)).Returns(40);

            Line(Storage()).Should().Be("SSD  temp=40C activity=0.8% responseTime=0.11ms");
        }

        [Test]
        public void Storage_WithoutASystemDisk_ReportsNotAvailable()
        {
            Line(Storage()).Should().Be("SSD  temp=n/a activity=n/a responseTime=n/a");
            _drives.Invocations.Should().BeEmpty();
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

        private CpuCollector Cpu() => new(_hardware.Object, _counters.Object, _driver.Object, Switches());

        private StorageCollector Storage() => new(_drives.Object, _counters.Object, Switches());

        private ProcessCollector Processes() => new(_processes.Object, Switches());

        private ContainerCollector Docker() => new(_containers.Object, Switches());

        private void Containers(params ContainerInfo[] containers) =>
            _containers.Setup(reader => reader.ReadRunning()).Returns(containers);

        private void Running(params string[] names) =>
            _processes.Setup(reader => reader.ReadFileNames()).Returns(names);

        private void InstallDriver() =>
            _driver.SetupGet(driver => driver.InstalledVersion).Returns(new Version(2, 2, 0));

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
