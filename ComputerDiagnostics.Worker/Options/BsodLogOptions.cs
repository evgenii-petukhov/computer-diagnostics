namespace ComputerDiagnostics.Worker.Options
{
    public sealed class BsodLogOptions
    {
        public bool Enabled { get; set; } = true;

        /// <summary>How much of the hourly log an entry holds.</summary>
        public int Minutes { get; set; } = 2;
    }
}
