using System.Globalization;

namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>A single cell of a <see cref="Matrix"/>.</summary>
public sealed class MatrixCell
{
    public MatrixCell(MatrixColumn column, object? value, string? rawText, string? error)
    {
        Column = column;
        Value = value;
        RawText = rawText;
        Error = error;
    }

    public MatrixColumn Column { get; }

    /// <summary>
    /// The typed value: <see cref="string"/> for text, textarea, dropdown and link columns,
    /// <see cref="decimal"/> for number and currency, <see cref="bool"/> for checkbox and <see cref="DateOnly"/> for date.
    /// Null when empty or invalid.
    /// </summary>
    public object? Value { get; }

    /// <summary>The stored text when the value could not be read as the column's type.</summary>
    public string? RawText { get; }

    /// <summary>Why the cell is invalid, or null.</summary>
    public string? Error { get; }

    public bool HasValue => Value switch
    {
        null => false,
        string s => !string.IsNullOrWhiteSpace(s),
        bool b => b,
        _ => true,
    };

    /// <summary>Gets the value as <typeparamref name="T"/>, or default when empty or of another type.</summary>
    public T? GetValue<T>() => Value is T typed ? typed : default;

    /// <summary>The value formatted for display with the current culture.</summary>
    public string Text => Format(CultureInfo.CurrentCulture);

    /// <summary>Formats the value for display.</summary>
    /// <param name="culture">Culture for numbers, currency and dates.</param>
    /// <param name="dateFormat">Optional .NET date format, for example "d MMM yyyy". Defaults to the culture's short date.</param>
    /// <param name="trueText">Text for a ticked checkbox.</param>
    /// <param name="falseText">Text for an unticked checkbox.</param>
    public string Format(CultureInfo culture, string? dateFormat = null, string trueText = "Yes", string falseText = "No")
    {
        if (Value is null)
        {
            return Column.Type == MatrixColumnType.Checkbox ? falseText : RawText ?? string.Empty;
        }

        return Value switch
        {
            bool b => b ? trueText : falseText,
            decimal d when Column.Type == MatrixColumnType.Currency => CurrencyFormatter.Format(d, Column.CurrencyCode, culture),
            decimal d => d.ToString("#,##0.##########", culture),
            DateOnly date => date.ToString(string.IsNullOrEmpty(dateFormat) ? "d" : dateFormat, culture),
            _ => Value.ToString() ?? string.Empty,
        };
    }

    public override string ToString() => Text;
}
