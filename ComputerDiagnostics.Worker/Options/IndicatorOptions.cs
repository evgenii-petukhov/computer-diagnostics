namespace ComputerDiagnostics.Worker.Options
{
    public sealed class IndicatorOptions
    {
        public CpuIndicators Cpu { get; set; } = new();

        public MemoryIndicators Memory { get; set; } = new();

        public SsdIndicators Ssd { get; set; } = new();

        public GpuIndicators IntegratedGpu { get; set; } = new();

        public DedicatedGpuIndicators DedicatedGpu { get; set; } = new();

        public bool PreviousBsod { get; set; } = true;
    }

    public sealed class CpuIndicators
    {
        public bool Utilization { get; set; } = true;

        public bool Frequency { get; set; } = true;

        public bool Voltage { get; set; } = true;

        public bool Temperature { get; set; } = true;
    }

    public sealed class MemoryIndicators
    {
        public bool Temperature { get; set; } = true;
    }

    public sealed class SsdIndicators
    {
        public bool Activity { get; set; } = true;

        public bool ResponseTime { get; set; } = true;

        public bool Temperature { get; set; } = true;
    }

    public class GpuIndicators
    {
        public bool Temperature { get; set; } = true;
    }

    public sealed class DedicatedGpuIndicators : GpuIndicators
    {
        public bool HotSpotTemperature { get; set; } = true;
    }
}
