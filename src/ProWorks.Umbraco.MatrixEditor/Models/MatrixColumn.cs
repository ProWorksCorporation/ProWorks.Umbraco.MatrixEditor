namespace ProWorks.Umbraco.MatrixEditor.Models;

public enum MatrixColumnType
{
    Text,
    Textarea,
    Number,
    Currency,
    Checkbox,
    Date,
    Dropdown,
    Link,
}

public enum MatrixAlignment
{
    Start,
    Center,
    End,
}

/// <summary>A column of a <see cref="Matrix"/>.</summary>
public sealed class MatrixColumn
{
    public MatrixColumn(
        int index,
        string key,
        string label,
        MatrixColumnType type,
        MatrixAlignment alignment,
        bool isHighlighted,
        bool isRequired,
        string? currencyCode,
        IReadOnlyList<string> options,
        bool isEditorDefined)
    {
        Index = index;
        Key = key;
        Label = label;
        Type = type;
        Alignment = alignment;
        IsHighlighted = isHighlighted;
        IsRequired = isRequired;
        CurrencyCode = currencyCode;
        Options = options;
        IsEditorDefined = isEditorDefined;
    }

    public int Index { get; }

    /// <summary>Stable key. Cell values are stored against this.</summary>
    public string Key { get; }

    /// <summary>The heading. Empty when none was set.</summary>
    public string Label { get; }

    public MatrixColumnType Type { get; }

    /// <summary>Configured alignment, defaulting to End for numbers and currency and Center for checkboxes.</summary>
    public MatrixAlignment Alignment { get; }

    /// <summary>True when the column is marked as highlighted, for example a recommended plan.</summary>
    public bool IsHighlighted { get; }

    public bool IsRequired { get; }

    /// <summary>ISO 4217 code for currency columns.</summary>
    public string? CurrencyCode { get; }

    /// <summary>Dropdown options.</summary>
    public IReadOnlyList<string> Options { get; }

    /// <summary>True when an editor added this column on the content item.</summary>
    public bool IsEditorDefined { get; }

    public override string ToString() => Label;
}
