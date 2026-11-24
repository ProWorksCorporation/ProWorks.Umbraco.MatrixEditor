namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>Delivery API shape of a matrix: column metadata plus rows of typed values keyed by column key.</summary>
public sealed class MatrixDeliveryApiValue
{
    public string? Caption { get; init; }

    public string? Footnote { get; init; }

    public required IReadOnlyList<Column> Columns { get; init; }

    public required IReadOnlyList<Row> Rows { get; init; }

    public static MatrixDeliveryApiValue From(Matrix matrix) => new()
    {
        Caption = matrix.Caption,
        Footnote = matrix.Footnote,
        Columns = matrix.Columns.Select(c => new Column
        {
            Key = c.Key,
            Label = c.Label,
            Type = c.Type.ToString().ToLowerInvariant(),
            Align = c.Alignment.ToString().ToLowerInvariant(),
            Highlight = c.IsHighlighted,
            Currency = c.CurrencyCode,
        }).ToList(),
        Rows = matrix.Rows.Select(r => new Row
        {
            Label = r.Label,
            Cells = r.Cells.ToDictionary(
                c => c.Column.Key,
                c => c.Value is DateOnly d ? d.ToString("yyyy-MM-dd") : c.Value),
        }).ToList(),
    };

    public sealed class Column
    {
        public required string Key { get; init; }

        public required string Label { get; init; }

        public required string Type { get; init; }

        public required string Align { get; init; }

        public bool Highlight { get; init; }

        public string? Currency { get; init; }
    }

    public sealed class Row
    {
        public string? Label { get; init; }

        public required IReadOnlyDictionary<string, object?> Cells { get; init; }
    }
}
