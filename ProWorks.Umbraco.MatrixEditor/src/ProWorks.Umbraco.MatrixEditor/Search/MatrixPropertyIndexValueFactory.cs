using System.Text;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.Search;

/// <summary>
/// Indexes a matrix as plain text (caption, footnote, editor column headings, row labels and cell values)
/// instead of raw JSON, so Examine and backoffice search match what editors typed.
/// </summary>
public sealed class MatrixPropertyIndexValueFactory : IPropertyIndexValueFactory
{
    public IEnumerable<IndexValue> GetIndexValues(
        IProperty property,
        string? culture,
        string? segment,
        bool published,
        IEnumerable<string> availableCultures,
        IDictionary<Guid, IContentType> contentTypeDictionary)
    {
        MatrixStoredValue? value = MatrixStoredValue.Parse(property.GetValue(culture, segment, published));
        string text = value is null ? string.Empty : ToText(value);

        return
        [
            new IndexValue
            {
                Culture = culture,
                FieldName = property.Alias,
                Values = string.IsNullOrEmpty(text) ? [] : [text],
            },
        ];
    }

    /// <summary>Flattens a stored matrix into searchable text.</summary>
    public static string ToText(MatrixStoredValue value)
    {
        var builder = new StringBuilder();
        void Add(string? part)
        {
            if (!string.IsNullOrWhiteSpace(part))
            {
                builder.Append(part.Trim()).Append(' ');
            }
        }

        Add(value.Caption);
        foreach (MatrixStoredColumn column in value.Columns ?? [])
        {
            Add(column.Label);
        }

        foreach (MatrixStoredRow row in value.Rows)
        {
            Add(row.Label);
            foreach (var cell in row.Cells.Values)
            {
                switch (cell.ValueKind)
                {
                    case System.Text.Json.JsonValueKind.String:
                        Add(cell.GetString());
                        break;
                    case System.Text.Json.JsonValueKind.Number:
                        Add(cell.GetRawText());
                        break;
                }
            }
        }

        Add(value.Footnote);
        return builder.ToString().TrimEnd();
    }
}
