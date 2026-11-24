namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>
/// Strongly typed value of a Matrix property, shaped by its data type configuration.
/// </summary>
public sealed class Matrix
{
    public Matrix(
        IReadOnlyList<MatrixColumn> columns,
        IReadOnlyList<MatrixRow> rows,
        bool showRowLabels,
        string? caption,
        string? footnote)
    {
        Columns = columns;
        Rows = rows;
        ShowRowLabels = showRowLabels;
        Caption = string.IsNullOrWhiteSpace(caption) ? null : caption;
        Footnote = string.IsNullOrWhiteSpace(footnote) ? null : footnote;
    }

    public IReadOnlyList<MatrixColumn> Columns { get; }

    public IReadOnlyList<MatrixRow> Rows { get; }

    /// <summary>True when the data type shows row labels.</summary>
    public bool ShowRowLabels { get; }

    /// <summary>The table's title, when the editor added one.</summary>
    public string? Caption { get; }

    /// <summary>Fine print shown under the table, when the editor added one.</summary>
    public string? Footnote { get; }

    public bool HasColumnLabels => Columns.Any(c => !string.IsNullOrWhiteSpace(c.Label));

    /// <summary>True when there is at least one non-empty cell.</summary>
    public bool HasValues => Rows.Any(r => r.HasValues);

    /// <summary>Gets a column by key or label (case-insensitive), or null.</summary>
    public MatrixColumn? GetColumn(string keyOrLabel) =>
        Columns.FirstOrDefault(c => string.Equals(c.Key, keyOrLabel, StringComparison.Ordinal))
        ?? Columns.FirstOrDefault(c => string.Equals(c.Label, keyOrLabel, StringComparison.OrdinalIgnoreCase));

    /// <summary>All cells in a column, top to bottom.</summary>
    public IEnumerable<MatrixCell> GetColumnCells(string keyOrLabel)
    {
        MatrixColumn? column = GetColumn(keyOrLabel);
        return column is null ? [] : Rows.Select(r => r.Cells[column.Index]);
    }

    /// <summary>Gets the first row with this label (case-insensitive), or null.</summary>
    public MatrixRow? GetRow(string label) =>
        Rows.FirstOrDefault(r => string.Equals(r.Label, label, StringComparison.OrdinalIgnoreCase));

    /// <summary>Finds a cell by row label and column key or label, e.g. <c>matrix.Find("Weight", "Large")</c>.</summary>
    public MatrixCell? Find(string rowLabel, string column) => GetRow(rowLabel)?[column];

    /// <summary>Gets a cell by zero-based row index and column key or label, or null.</summary>
    public MatrixCell? this[int row, string column] => row >= 0 && row < Rows.Count ? Rows[row][column] : null;

    /// <summary>Gets a cell by zero-based row and column index, or null.</summary>
    public MatrixCell? this[int row, int column] => row >= 0 && row < Rows.Count ? Rows[row][column] : null;

    /// <summary>
    /// Rows as dictionaries of typed values keyed by column label (or key, when a column has no label).
    /// Handy for JSON, charts and LINQ.
    /// </summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> ToDictionaries() =>
        Rows.Select(r =>
            {
                var dictionary = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (MatrixCell cell in r.Cells)
                {
                    dictionary.TryAdd(string.IsNullOrWhiteSpace(cell.Column.Label) ? cell.Column.Key : cell.Column.Label, cell.Value);
                }

                return (IReadOnlyDictionary<string, object?>)dictionary;
            })
            .ToList();
}
