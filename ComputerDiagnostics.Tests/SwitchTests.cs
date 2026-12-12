using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using ComputerDiagnostics.Worker.Startup;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WorkerService = ComputerDiagnostics.Worker.Worker;

namespace ComputerDiagnostics.Tests
{
    public class SwitchTests
    {
        private Mock<IHardwareReader> _hardware = null!;
        private Mock<ICounterReader> _counters = null!;
        private IndicatorOptions _indicators = null!;
        private Mock<IDriveTemperatureReader> _drives = null!;

        [SetUp]
        public void SetUp()
        {
            _hardware = new Mock<IHardwareReader>();
            _hardware.Setup(reader => reader.Read(It.IsAny<HardwareKind>())).Returns([]);
            _counters = new Mock<ICounterReader>();
            _counters.Setup(reader => reader.GetInstances(It.IsAny<string>())).Returns([]);
            _indicators = new IndicatorOptions();
            _drives = new Mock<IDriveTemperatureReader>();
        }

        [Test]
        public void WithEverythingOff_NoCollectorIsEnabledAndNothingIsQueried()
        {
            SwitchEverythingOff();

            var collectors = Collectors();

            collectors.Should().OnlyContain(collector => !collector.IsEnabled);
            collectors.SelectMany(collector => collector.Collect()).Should().BeEmpty();
            _hardware.Invocations.Should().BeEmpty();
            _counters.Invocations.Should().BeEmpty();
            _drives.Invocations.Should().BeEmpty();
        }

        [TestCase("load")]
        [TestCase("freqAvg")]
        [TestCase("voltage")]
        [TestCase("tempZone")]
        public void Cpu_LeavesOutOnlyTheSwitchedOffIndicator(string name)
        {
            _indicators.Cpu.Utilization = name != "load";
            _indicators.Cpu.Frequency = name != "freqAvg";
            _indicators.Cpu.Voltage = name != "voltage";
            _indicators.Cpu.Temperature = name != "tempZone";

            var names = Cpu().Collect().Select(reading => reading.Name);

            names.Should().HaveCount(3).And.NotContain(name);
        }

        [Test]
        public void Cpu_WithoutUtilization_DoesNotAccessTheProcessorSensors()
        {
            _indicators.Cpu.Utilization = false;

            Cpu().Collect();

            _hardware.Invocations.Should().BeEmpty();
        }

        [Test]
        public void Cpu_WithoutFrequencyAndTemperature_ReadsNoCounters()
        {
            _indicators.Cpu.Frequency = false;
            _indicators.Cpu.Temperature = false;

            Cpu().Collect();

            _counters.Invocations.Should().BeEmpty();
        }

        [Test]
        public void Storage_WithTemperatureOnly_ReadsNoCounters()
        {
            _indicators.Ssd.Activity = false;
            _indicators.Ssd.ResponseTime = false;

            var readings = Storage().Collect();

            readings.Should().ContainSingle().Which.Name.Should().Be("temp");
            _counters.Invocations.Should().BeEmpty();
        }

        [Test]
        public void Storage_WithoutTemperature_DoesNotAccessTheDrive()
        {
            _indicators.Ssd.Temperature = false;

            var readings = Storage().Collect();

            readings.Select(reading => reading.Name).Should().Equal("activity", "responseTime");
            _hardware.Invocations.Should().BeEmpty();
        }

        [Test]
        public void DedicatedGpu_LeavesOutTheSwitchedOffTemperature()
        {
            _indicators.DedicatedGpu.Temperature = false;

            var readings = new DedicatedGpuCollector(_hardware.Object, Switches()).Collect();

            readings.Should().ContainSingle().Which.Name.Should().Be("hotSpot");
        }

        [TestCase("maxTemp")]
        [TestCase("maxVoltage")]
        [TestCase("maxFreq")]
        [TestCase("maxLoad")]
        public void CpuCores_LeavesOutOnlyTheSwitchedOffIndicator(string name)
        {
            _indicators.Cpu.Temperature = name != "maxTemp";
            _indicators.Cpu.Voltage = name != "maxVoltage";
            _indicators.Cpu.Frequency = name != "maxFreq";
            _indicators.Cpu.Utilization = name != "maxLoad";

            var names = new CpuCoreCollector(_hardware.Object, Switches()).Collect().Select(reading => reading.Name);

            names.Should().HaveCount(3).And.NotContain(name);
        }

        [TestCase(false, true, "temp")]
        [TestCase(true, false, "load")]
        public void MemoryUsage_LeavesOutTheSwitchedOffIndicator(bool load, bool temperature, string remaining)
        {
            _indicators.Memory.Utilization = load;
            _indicators.Memory.Temperature = temperature;

            var readings = new MemoryUsageCollector(_hardware.Object, Switches()).Collect();

            readings.Should().ContainSingle().Which.Name.Should().Be(remaining);
        }

        [Test]
        public void Worker_SkipsDisabledComponents()
        {
            var disabled = new Mock<IDataCollector>();
            var options = Options.Create(new SamplingOptions());

            new WorkerService([disabled.Object], options, Mock.Of<ISampleBoundary>(), Mock.Of<ILogger<WorkerService>>())
                .Sample();

            disabled.Verify(collector => collector.Collect(), Times.Never);
        }

        [Test]
        public void StartupReport_WithEverythingOff_ReadsNoHardwareAndNoEventLog()
        {
            SwitchEverythingOff();
            var events = new Mock<IEventLogReader>();

            new StartupReport(
                Collectors(), Switches(), new PreviousBsodLookup(events.Object), Mock.Of<IDriverStatus>(),
                Mock.Of<ILogger<StartupReport>>())
                .Write();

            events.Invocations.Should().BeEmpty();
            _hardware.Invocations.Should().BeEmpty();
        }

        private void SwitchEverythingOff() => _indicators = new IndicatorOptions
        {
            Cpu = new() { Utilization = false, Frequency = false, Voltage = false, Temperature = false },
            Memory = new() { Temperature = false, Utilization = false },
            Ssd = new() { Activity = false, ResponseTime = false, Temperature = false },
            DedicatedGpu = new() { Temperature = false, HotSpotTemperature = false },
            PreviousBsod = false,
        };

        private IOptions<DiagnosticsOptions> Switches() =>
            Options.Create(new DiagnosticsOptions { Indicators = _indicators });

        private CpuCollector Cpu() => new(_hardware.Object, _counters.Object, Switches());

        private StorageCollector Storage() => new(_hardware.Object, _counters.Object, Switches());

        private IDataCollector[] Collectors() =>
        [
            Cpu(),
            new MemoryCollector(Switches()),
            Storage(),
            new DedicatedGpuCollector(_hardware.Object, Switches()),
            new CpuCoreCollector(_hardware.Object, Switches()),
            new MemoryUsageCollector(_hardware.Object, Switches()),
            new DriveTemperatureCollector(_drives.Object, _counters.Object, Switches()),
        ];
    }
}
