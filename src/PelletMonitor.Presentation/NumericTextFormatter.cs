using System.Globalization;

namespace PelletMonitor.Presentation;

public static class NumericTextFormatter
{
    public static string Format(decimal value)
    {
        return value.ToString("0.##", CultureInfo.CurrentCulture);
    }
}
