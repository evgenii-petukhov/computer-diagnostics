using System.Globalization;
using ComputerDiagnostics.Worker.Collectors;

namespace ComputerDiagnostics.Worker
{
    public static class ReadingFormatter
    {
        public static string Format(string component, IEnumerable<Reading> readings) =>
            $"{component,-4} {string.Join(' ', readings.Select(Format))}";

        private static string Format(Reading reading)
        {
            if (reading.Text is { } text)
            {
                return $"{reading.Name}={text}";
            }

            if (reading.Value is not { } value)
            {
                return $"{reading.Name}=n/a";
            }

            var format = reading.Unit switch
            {
                "%" => "0.0",
                "V" or "ms" => "0.00",
                _ => "0",
            };

            return $"{reading.Name}={value.ToString(format, CultureInfo.InvariantCulture)}{reading.Unit}";
        }
    }
}
