using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>Builds a typed <see cref="Matrix"/> from a stored value and its data type configuration.</summary>
public static partial class MatrixFactory
{
    /// <summary>
    /// Creates a matrix. Rows and cells always match the configuration: fixed matrices expose the configured
    /// number of rows, cells for removed columns are ignored, and cells for new columns are empty.
    /// </summary>
    public static Matrix Create(MatrixConfiguration? configuration, MatrixStoredValue? value)
    {
        MatrixConfiguration config = configuration ?? new MatrixConfiguration();
        IReadOnlyList<MatrixColumn> columns = CreateColumns(config, value);
        List<MatrixStoredRow> source = value?.Rows ?? [];

        if (source.Count == 0 || !source.Any(r => r.HasContent()))
        {
            return new Matrix(columns, [], config.ShowRowLabels, value?.Caption, value?.Footnote);
        }

        int rowCount = config.ManageRows ? source.Count : Math.Max(1, config.Rows);
        var rows = new List<MatrixRow>(rowCount);
        for (int i = 0; i < rowCount; i++)
        {
            MatrixStoredRow? stored = i < source.Count ? source[i] : null;
            var cells = new MatrixCell[columns.Count];
            foreach (MatrixColumn column in columns)
            {
                JsonElement raw = stored?.Cells is not null && stored.Cells.TryGetValue(column.Key, out JsonElement e) ? e : default;
                cells[column.Index] = CreateCell(column, raw);
            }

            rows.Add(new MatrixRow(i, RowLabel(config, stored, i), cells));
        }

        return new Matrix(columns, rows, config.ShowRowLabels, value?.Caption, value?.Footnote);
    }

    private static string? RowLabel(MatrixConfiguration config, MatrixStoredRow? row, int index)
    {
        if (!config.ShowRowLabels)
        {
            return null;
        }

        string? label = config.EditableRowLabels
            ? row?.Label
            : index < config.RowLabels.Count ? config.RowLabels[index] : null;
        return string.IsNullOrWhiteSpace(label) ? null : label;
    }

    private static IReadOnlyList<MatrixColumn> CreateColumns(MatrixConfiguration config, MatrixStoredValue? value)
    {
        var columns = new List<MatrixColumn>();
        foreach (MatrixColumnConfiguration c in config.Columns.Where(c => !string.IsNullOrEmpty(c.Key)))
        {
            MatrixColumnType type = ParseType(c.Type);
            columns.Add(new MatrixColumn(
                columns.Count,
                c.Key,
                c.Label?.Trim() ?? string.Empty,
                type,
                ParseAlignment(c.Align, type),
                c.Highlight,
                c.Required,
                string.IsNullOrWhiteSpace(c.Currency) ? null : c.Currency.Trim().ToUpperInvariant(),
                c.Options ?? [],
                isEditorDefined: false));
        }

        if (config.ManageColumns && value?.Columns is { Count: > 0 } editorColumns)
        {
            foreach (MatrixStoredColumn c in editorColumns.Where(c => !string.IsNullOrEmpty(c.Key)))
            {
                columns.Add(new MatrixColumn(columns.Count, c.Key, c.Label?.Trim() ?? string.Empty, MatrixColumnType.Text, MatrixAlignment.Start, false, false, null, [], isEditorDefined: true));
            }
        }

        return columns;
    }

    internal static MatrixColumnType ParseType(string? type) =>
        Enum.TryParse(type, ignoreCase: true, out MatrixColumnType parsed) ? parsed : MatrixColumnType.Text;

    private static MatrixAlignment ParseAlignment(string? align, MatrixColumnType type) => align?.ToLowerInvariant() switch
    {
        "start" => MatrixAlignment.Start,
        "center" => MatrixAlignment.Center,
        "end" => MatrixAlignment.End,
        _ => type switch
        {
            MatrixColumnType.Number or MatrixColumnType.Currency => MatrixAlignment.End,
            MatrixColumnType.Checkbox => MatrixAlignment.Center,
            _ => MatrixAlignment.Start,
        },
    };

    /// <summary>Reads a stored cell as the column's type, and validates it.</summary>
    internal static MatrixCell CreateCell(MatrixColumn column, JsonElement raw)
    {
        if (MatrixStoredRow.IsEmpty(raw))
        {
            object? empty = column.Type == MatrixColumnType.Checkbox ? false : null;
            string? requiredError = column.IsRequired && column.Type != MatrixColumnType.Checkbox ? "is required" : null;
            return new MatrixCell(column, empty, null, requiredError);
        }

        string text = raw.ValueKind == JsonValueKind.String ? raw.GetString()! : raw.GetRawText();

        switch (column.Type)
        {
            case MatrixColumnType.Number:
            case MatrixColumnType.Currency:
                if (raw.ValueKind == JsonValueKind.Number && raw.TryGetDecimal(out decimal number))
                {
                    return new MatrixCell(column, number, null, null);
                }

                return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out number)
                    ? new MatrixCell(column, number, null, null)
                    : new MatrixCell(column, null, text, "must be a number");

            case MatrixColumnType.Checkbox:
                bool ticked = raw.ValueKind == JsonValueKind.True || TruthyRegex().IsMatch(text.Trim());
                return new MatrixCell(column, ticked, null, null);

            case MatrixColumnType.Date:
                return DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date)
                    ? new MatrixCell(column, date, null, null)
                    : new MatrixCell(column, null, text, "must be a valid date");

            case MatrixColumnType.Dropdown:
                return column.Options.Contains(text)
                    ? new MatrixCell(column, text, null, null)
                    : new MatrixCell(column, null, text, "must be one of the listed options");

            case MatrixColumnType.Link:
                return LinkRegex().IsMatch(text.Trim())
                    ? new MatrixCell(column, text.Trim(), null, null)
                    : new MatrixCell(column, null, text, "must be a URL starting with https://, /, mailto: or tel:");

            default:
                return new MatrixCell(column, text, null, null);
        }
    }

    [GeneratedRegex("^(true|yes|y|1|x|✓|✔|on)$", RegexOptions.IgnoreCase)]
    private static partial Regex TruthyRegex();

    [GeneratedRegex(@"^(https?://\S+|mailto:\S+|tel:\S+|/\S*|#\S*)$", RegexOptions.IgnoreCase)]
    private static partial Regex LinkRegex();
}
