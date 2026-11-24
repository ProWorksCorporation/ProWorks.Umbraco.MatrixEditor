namespace ProWorks.Umbraco.MatrixEditor.Models;

/// <summary>A row of a <see cref="Matrix"/>.</summary>
public sealed class MatrixRow
{
    public MatrixRow(int index, string? label, IReadOnlyList<MatrixCell> cells)
    {
        Index = index;
        Label = label;
        Cells = cells;
    }

    public int Index { get; }

    /// <summary>The row label, when row labels are shown and one is set.</summary>
    public string? Label { get; }

    /// <summary>One cell per column, in column order.</summary>
    public IReadOnlyList<MatrixCell> Cells { get; }

    public bool HasValues => Cells.Any(c => c.HasValue);

    /// <summary>Gets the cell for a column key or label (case-insensitive), or null.</summary>
    public MatrixCell? this[string column] =>
        Cells.FirstOrDefault(c => string.Equals(c.Column.Key, column, StringComparison.Ordinal))
        ?? Cells.FirstOrDefault(c => string.Equals(c.Column.Label, column, StringComparison.OrdinalIgnoreCase));

    /// <summary>Gets the cell at a zero-based column index, or null.</summary>
    public MatrixCell? this[int column] => column >= 0 && column < Cells.Count ? Cells[column] : null;
}
