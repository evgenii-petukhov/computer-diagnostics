using System.Text.Json;
using System.Text.Json.Nodes;
using ComputerDiagnostics.Worker.Options;
using FluentAssertions;

namespace ComputerDiagnostics.Tests
{
    public class OptionsTests
    {
        private TemporaryDirectory _directory = null!;

        [SetUp]
        public void SetUp() => _directory = new TemporaryDirectory();

        [TearDown]
        public void TearDown() => _directory.Dispose();

        [Test]
        public void AppSettingsFile_HoldsExactlyTheClassDefaults()
        {
            var file = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.json")));
            var defaults = JsonSerializer.SerializeToNode(
                new AppSettings(new SamplingOptions(), new DiagnosticsOptions()));

            JsonNode.DeepEquals(file, defaults).Should().BeTrue("the file is {0} and the defaults are {1}", file, defaults);
        }

        [Test]
        public void Load_WithoutSettings_UsesTheDefaults()
        {
            var settings = Load("{}");

            settings.Sampling.IntervalSeconds.Should().Be(15);
            settings.Diagnostics.RetainedFileCount.Should().Be(2);
            settings.Diagnostics.Indicators.Cpu.Voltage.Should().BeTrue();
            settings.Diagnostics.BsodLog.Enabled.Should().BeTrue();
            settings.Diagnostics.BsodLog.Minutes.Should().Be(2);
        }

        [Test]
        public void Load_AppliesValuesFromTheFile()
        {
            var settings = Load("""
                {
                  // comments and trailing commas are allowed
                  "Sampling": { "IntervalSeconds": 30 },
                  "Diagnostics": { "Indicators": { "DedicatedGpu": { "HotSpotTemperature": false }, } },
                }
                """);

            settings.Sampling.IntervalSeconds.Should().Be(30);
            settings.Diagnostics.Indicators.DedicatedGpu.HotSpotTemperature.Should().BeFalse();
            settings.Diagnostics.Indicators.DedicatedGpu.Temperature.Should().BeTrue();
        }

        [TestCase("""{ "Sampling": { "IntervalSeconds": 0 } }""", "Sampling:IntervalSeconds")]
        [TestCase("""{ "Sampling": { "IntervalSeconds": 3601 } }""", "Sampling:IntervalSeconds")]
        [TestCase("""{ "Sampling": { "IntervalSeconds": "15" } }""", "Sampling:IntervalSeconds")]
        [TestCase("""{ "Sampling": { "IntervalSeconds": 1.5 } }""", "Sampling:IntervalSeconds")]
        [TestCase("""{ "Sampling": 15 }""", "Sampling")]
        [TestCase("""{ "Samplng": { "IntervalSeconds": 15 } }""", "Samplng")]
        [TestCase("""{ "Logging": {} }""", "Logging")]
        [TestCase("""{ "Diagnostics": { "RetainedFileCount": 0 } }""", "Diagnostics:RetainedFileCount")]
        [TestCase("""{ "Diagnostics": { "RetainedFileCount": 169 } }""", "Diagnostics:RetainedFileCount")]
        [TestCase("""{ "Diagnostics": { "LogDirectory": "logs" } }""", "Diagnostics:LogDirectory")]
        [TestCase("""{ "Diagnostics": { "LogDirectory": "" } }""", "Diagnostics:LogDirectory")]
        [TestCase("""{ "Diagnostics": { "BsodLog": null } }""", "Diagnostics:BsodLog")]
        [TestCase("""{ "Diagnostics": { "BsodLog": { "Minutes": 0 } } }""", "Diagnostics:BsodLog:Minutes")]
        [TestCase("""{ "Diagnostics": { "BsodLog": { "Minutes": 61 } } }""", "Diagnostics:BsodLog:Minutes")]
        [TestCase("""{ "Diagnostics": { "Indicators": null } }""", "Diagnostics:Indicators")]
        [TestCase("""{ "Diagnostics": { "Indicators": { "Cpu": null } } }""", "Diagnostics:Indicators:Cpu")]
        [TestCase("""{ "Diagnostics": { "Indicators": { "Cpu": { "Voltage": "no" } } } }""", "Diagnostics:Indicators:Cpu:Voltage")]
        [TestCase("""{ "Diagnostics": { "Indicators": { "Cpu": { "Volts": true } } } }""", "Diagnostics:Indicators:Cpu:Volts")]
        [TestCase("""{ "Diagnostics": { "Indicators": { "Memory": { "Temperature": true } } } }""", "Diagnostics:Indicators:Memory:Temperature")]
        public void Load_WithAnInvalidSetting_NamesIt(string json, string setting)
        {
            var load = () => Load(json);

            load.Should().Throw<SettingsException>()
                .Which.Errors.Should().ContainSingle()
                .Which.Should().Contain($"'{setting}'");
        }

        [Test]
        public void Load_WithBrokenJson_NamesTheFile()
        {
            var load = () => Load("""{ "Sampling": { "IntervalSeconds": 15 } "Diagnostics": {} }""");

            load.Should().Throw<SettingsException>()
                .Which.Errors.Should().ContainSingle()
                .Which.Should().StartWith("appsettings.json:");
        }

        [Test]
        public void Load_ChecksTheEnvironmentFileToo()
        {
            File.WriteAllText(_directory.File("appsettings.Testing.json"), """{ "Samplng": {} }""");

            var load = () => Load("{}");

            load.Should().Throw<SettingsException>().WithMessage("appsettings.Testing.json:*Samplng*");
        }

        [Test]
        public void Load_ValidatesCommandLineOverrides()
        {
            var load = () => Load("{}", "--Sampling:IntervalSeconds=0");

            load.Should().Throw<SettingsException>().WithMessage("*Sampling:IntervalSeconds*");
        }

        private AppSettings Load(string json, params string[] args)
        {
            File.WriteAllText(_directory.File("appsettings.json"), json);

            return SettingsLoader.Load(args, _directory.Path, "Testing").Settings;
        }
    }
}
