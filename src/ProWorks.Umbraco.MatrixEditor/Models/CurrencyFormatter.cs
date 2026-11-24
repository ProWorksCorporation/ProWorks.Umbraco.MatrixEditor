using System.Collections.Concurrent;
using System.Globalization;

namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>Formats amounts in a given ISO currency using the number conventions of the display culture.</summary>
internal static class CurrencyFormatter
{
    private static readonly ConcurrentDictionary<string, string> Symbols = new(StringComparer.OrdinalIgnoreCase);

    public static string Format(decimal amount, string? currencyCode, CultureInfo culture)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || culture.IsNeutralCulture || culture.Equals(CultureInfo.InvariantCulture))
        {
            return string.IsNullOrWhiteSpace(currencyCode)
                ? amount.ToString("N2", culture)
                : $"{currencyCode} {amount.ToString("N2", culture)}";
        }

        var format = (NumberFormatInfo)culture.NumberFormat.Clone();
        if (!IsCultureCurrency(culture, currencyCode))
        {
            format.CurrencySymbol = Symbols.GetOrAdd(currencyCode, FindSymbol);
        }

        return amount.ToString("C", format);
    }

    private static bool IsCultureCurrency(CultureInfo culture, string code)
    {
        try
        {
            return string.Equals(new RegionInfo(culture.Name).ISOCurrencySymbol, code, StringComparison.OrdinalIgnoreCase);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static string FindSymbol(string code)
    {
        foreach (CultureInfo c in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            try
            {
                var region = new RegionInfo(c.Name);
                if (string.Equals(region.ISOCurrencySymbol, code, StringComparison.OrdinalIgnoreCase))
                {
                    return region.CurrencySymbol;
                }
            }
            catch (ArgumentException)
            {
                // Some cultures have no region.
            }
        }

        return code.ToUpperInvariant() + " ";
    }
}
