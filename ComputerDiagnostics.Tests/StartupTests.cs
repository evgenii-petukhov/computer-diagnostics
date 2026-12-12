using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using ComputerDiagnostics.Worker.Startup;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace ComputerDiagnostics.Tests
{
    public class StartupTests
    {
        private static readonly DateTimeOffset Older = new(2026, 11, 1, 8, 0, 0, TimeSpan.FromHours(1));
        private static readonly DateTimeOffset Newer = new(2026, 12, 1, 9, 15, 2, TimeSpan.FromHours(1));

        private readonly List<string> _log = [];
        private Mock<IEventLogReader> _events = null!;
        private Mock<ILogger<StartupReport>> _logger = null!;
        private Mock<IDriverStatus> _driver = null!;

        [SetUp]
        public void SetUp()
        {
            _log.Clear();
            _driver = new Mock<IDriverStatus>();
            _events = new Mock<IEventLogReader>();
            _events.Setup(reader => reader.ReadNewestFirst(It.IsAny<string>(), It.IsAny<int>())).Returns([]);
            _logger = new Mock<ILogger<StartupReport>>();
            _logger
                .Setup(logger => logger.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(new InvocationAction(call => _log.Add($"{call.Arguments[2]}")));
        }

        [Test]
        public void Find_WithoutEvents_ReturnsNothing()
        {
            Find().Should().BeNull();
        }

        [Test]
        public void Find_ReadsTheStopCodeOfAnErrorReport()
        {
            ErrorReports(Entry(Newer, "param1", "0x000000d1 (0x0000000000000008, 0x0000000000000002)"));

            Find().Should().Be(new Bsod("0x000000D1", Newer));
        }

        [Test]
        public void Find_FallsBackToKernelPower_SkippingRestartsThatWereNotBsods()
        {
            KernelPower(Entry(Newer, "BugcheckCode", "0"), Entry(Older, "BugcheckCode", "159"));

            Find().Should().Be(new Bsod("0x0000009F", Older));
        }

        [Test]
        public void Find_ReturnsTheNewerOfBothSources()
        {
            ErrorReports(Entry(Older, "param1", "0x000000d1"));
            KernelPower(Entry(Newer, "BugcheckCode", "278"));

            Find().Should().Be(new Bsod("0x00000116", Newer));
        }

        [Test]
        public void Write_LogsVersionSensorsAndNoBsod()
        {
            Report(new IndicatorOptions(), Collector("CPU", new("load", 5, "%"), new("voltage", null, "V")),
                Collector("MEM", new Reading("temp", null, "C")));

            _log.Should().Equal(
                "Version 1.0.0. Disabled indicators: none",
                "PawnIO: not installed",
                "Sensors found: CPU load",
                "Previous BSOD: none found");
        }

        [Test]
        public void Write_ListsDisabledIndicators()
        {
            var indicators = new IndicatorOptions { PreviousBsod = false };
            indicators.Cpu.Voltage = false;
            indicators.DedicatedGpu.HotSpotTemperature = false;

            Report(indicators);

            _log[0].Should().EndWith(
                "Disabled indicators: Cpu:Voltage, DedicatedGpu:HotSpotTemperature, PreviousBsod");
        }

        [Test]
        public void Write_LogsTheDriverVersion()
        {
            _driver.SetupGet(driver => driver.InstalledVersion).Returns(new Version(2, 2, 0));

            Report(new IndicatorOptions());

            _log.Should().Contain("PawnIO: 2.2.0");
        }

        [Test]
        public void Write_WhenTheDriverStateCannotBeRead_LogsItAndContinues()
        {
            _driver.SetupGet(driver => driver.InstalledVersion).Throws(new UnauthorizedAccessException());

            Report(new IndicatorOptions());

            _log.Should().ContainInOrder("PawnIO: the driver state could not be read", "Previous BSOD: none found");
        }

        [Test]
        public void Write_LogsThePreviousBsod()
        {
            ErrorReports(Entry(Newer, "param1", "0x000000d1"));

            Report(new IndicatorOptions());

            _log.Should().Contain("Previous BSOD: stop code 0x000000D1, recorded 2026-12-01 09:15:02 +01:00");
        }

        [Test]
        public void Write_WhenTheEventLogCannotBeRead_LogsItAndContinues()
        {
            _events.Setup(reader => reader.ReadNewestFirst(It.IsAny<string>(), It.IsAny<int>()))
                .Throws(new UnauthorizedAccessException());

            var write = () => Report(new IndicatorOptions());

            write.Should().NotThrow();
            _log.Should().Contain("Previous BSOD: the event log could not be read");
        }

        [Test]
        public void Write_WhenACollectorFails_ReportsTheOthers()
        {
            var failing = new Mock<IDataCollector>();
            failing.SetupGet(collector => collector.Component).Returns("SSD");
            failing.SetupGet(collector => collector.IsEnabled).Returns(true);
            failing.Setup(collector => collector.Collect()).Throws(new IOException());

            Report(new IndicatorOptions(), failing.Object, Collector("dGPU", new Reading("temp", 44, "C")));

            _log.Should().ContainInOrder("SSD could not be read", "Sensors found: dGPU temp");
        }

        [Test]
        public void WindowsEventLogReader_ReadsNamedDataOfARealEvent()
        {
            // Windows logs this event at every boot.
            var boot = new WindowsEventLogReader()
                .ReadNewestFirst("Microsoft-Windows-Kernel-General", 12)
                .First();

            boot.Data.Should().ContainKey("StartTime");
            boot.Time.Should().BeBefore(DateTimeOffset.Now);
        }

        private Bsod? Find() => new PreviousBsodLookup(_events.Object).Find();

        private void Report(IndicatorOptions indicators, params IDataCollector[] collectors) =>
            new StartupReport(
                collectors,
                Options.Create(new DiagnosticsOptions { Indicators = indicators }),
                new PreviousBsodLookup(_events.Object),
                _driver.Object,
                _logger.Object).Write();

        private void ErrorReports(params EventEntry[] entries) => _events
            .Setup(reader => reader.ReadNewestFirst("Microsoft-Windows-WER-SystemErrorReporting", 1001))
            .Returns(entries);

        private void KernelPower(params EventEntry[] entries) => _events
            .Setup(reader => reader.ReadNewestFirst("Microsoft-Windows-Kernel-Power", 41))
            .Returns(entries);

        private static EventEntry Entry(DateTimeOffset time, string name, string value) =>
            new(time, new Dictionary<string, string> { [name] = value });

        private static IDataCollector Collector(string component, params Reading[] readings)
        {
            var collector = new Mock<IDataCollector>();
            collector.SetupGet(mock => mock.Component).Returns(component);
            collector.SetupGet(mock => mock.IsEnabled).Returns(true);
            collector.Setup(mock => mock.Collect()).Returns(readings);

            return collector.Object;
        }
    }
}
