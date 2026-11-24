using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.Serialization;

/// <summary>The JSON stored in the database for a Matrix property.</summary>
public sealed class MatrixStoredValue
{
    public string? Caption { get; set; }

    public string? Footnote { get; set; }

    /// <summary>Columns added by editors (when the data type allows it).</summary>
    public List<MatrixStoredColumn>? Columns { get; set; }

    public List<MatrixStoredRow> Rows { get; set; } = [];

    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Parses a stored or posted value (string, JsonNode, JsonElement or any serialisable object).
    /// Returns null for empty or unreadable input.
    /// </summary>
    public static MatrixStoredValue? Parse(object? source)
    {
        try
        {
            MatrixStoredValue? value = source switch
            {
                null => null,
                string s when string.IsNullOrWhiteSpace(s) => null,
                string s => JsonSerializer.Deserialize<MatrixStoredValue>(s, JsonOptions),
                JsonElement { ValueKind: JsonValueKind.Object } e => e.Deserialize<MatrixStoredValue>(JsonOptions),
                JsonElement => null,
                JsonObject o => o.Deserialize<MatrixStoredValue>(JsonOptions),
                JsonNode => null,
                _ => JsonSerializer.SerializeToElement(source, JsonOptions) is { ValueKind: JsonValueKind.Object } el
                    ? el.Deserialize<MatrixStoredValue>(JsonOptions)
                    : null,
            };
            if (value is not null)
            {
                value.Rows = value.Rows?.Where(r => r is not null).ToList() ?? [];
            }

            return value;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>True when at least one cell has a value.</summary>
    public bool HasContent() => Rows.Any(r => r.HasContent());

    public string Serialize() => JsonSerializer.Serialize(this, JsonOptions);
}

public sealed class MatrixStoredColumn
{
    public string Key { get; set; } = string.Empty;

    public string? Label { get; set; }
}

public sealed class MatrixStoredRow
{
    public string? Label { get; set; }

    public Dictionary<string, JsonElement> Cells { get; set; } = [];

    public bool HasContent() => Cells?.Values.Any(c => !IsEmpty(c)) ?? false;

    public static bool IsEmpty(JsonElement cell) => cell.ValueKind switch
    {
        JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.False => true,
        JsonValueKind.String => string.IsNullOrWhiteSpace(cell.GetString()),
        _ => false,
    };
}
