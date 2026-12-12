using ComputerDiagnostics.Worker.Collectors;
using ComputerDiagnostics.Worker.Hardware;
using ComputerDiagnostics.Worker.Options;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WorkerService = ComputerDiagnostics.Worker.Worker;

namespace ComputerDiagnostics.Tests
{
    public class WorkerTests
    {
        private readonly List<string> _events = [];
        private Mock<ILogger<WorkerService>> _logger = null!;

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            _logger = new Mock<ILogger<WorkerService>>();
            _logger
                .Setup(logger => logger.Log(
                    It.IsAny<LogLevel>(),
                    It.IsAny<EventId>(),
                    It.IsAny<It.IsAnyType>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()))
                .Callback(new InvocationAction(call =>
                    _events.Add($"{call.Arguments[0]}: {call.Arguments[2]}")));
        }

        [Test]
        public void Sample_LogsEachComponentBeforeReadingTheNext()
        {
            Sample(Collector("CPU"), Collector("MEM"));

            _events.Should().Equal(
                "read CPU", "Information: CPU  temp=n/a",
                "read MEM", "Information: MEM  temp=n/a");
        }

        [Test]
        public void Sample_WhenOneCollectorFails_ContinuesWithTheOthers()
        {
            var failing = new Mock<IDataCollector>();
            failing.SetupGet(collector => collector.Component).Returns("SSD");
            failing.SetupGet(collector => collector.IsEnabled).Returns(true);
            failing.Setup(collector => collector.Collect()).Throws(new IOException("drive gone"));

            Sample(failing.Object, Collector("dGPU"));

            _events.Should().Equal(
                "Error: SSD could not be read",
                "read dGPU", "Information: dGPU temp=n/a");
        }

        [Test]
        public void Sample_LogsOneLinePerComponentInOrder()
        {
            var hardware = Mock.Of<IHardwareReader>(reader => reader.Read(It.IsAny<HardwareKind>()) == new SensorValue[0]);
            var counters = Mock.Of<ICounterReader>(reader => reader.GetInstances(It.IsAny<string>()) == new string[0]);
            var driver = Mock.Of<IDriverStatus>(status => status.InstalledVersion == new Version(2, 2, 0));
            var options = Options.Create(new DiagnosticsOptions());

            // The registration order of Program.cs.
            Sample(
                new CpuCollector(hardware, counters, driver, options),
                new MemoryCollector(Mock.Of<IMemoryReader>(), options),
                new StorageCollector(Mock.Of<IDriveTemperatureReader>(), counters, options),
                new DedicatedGpuCollector(hardware, options),
                new ProcessCollector(Mock.Of<IProcessReader>(reader => reader.ReadFileNames() == null), options),
                new ContainerCollector(Mock.Of<IContainerReader>(reader => reader.ReadRunning() == null), options));

            _events.Should().Equal(
                "Information: CPU  maxTemp=n/a maxVoltage=n/a maxFreq=n/a maxLoad=n/a",
                "Information: MEM  load=n/a",
                "Information: SSD  temp=n/a activity=n/a responseTime=n/a",
                "Information: dGPU temp=n/a hotSpot=n/a",
                "Information: PROC count=n/a names=n/a",
                "Information: DOCK count=n/a names=n/a");
        }

        private void Sample(params IDataCollector[] collectors) =>
            new WorkerService(
                collectors, Options.Create(new SamplingOptions()), _logger.Object).Sample();

        private IDataCollector Collector(string component)
        {
            var collector = new Mock<IDataCollector>();
            collector.SetupGet(mock => mock.Component).Returns(component);
            collector.SetupGet(mock => mock.IsEnabled).Returns(true);
            collector.Setup(mock => mock.Collect())
                .Callback(() => _events.Add($"read {component}"))
                .Returns([new Reading("temp", null, "C")]);

            return collector.Object;
        }
    }
}
