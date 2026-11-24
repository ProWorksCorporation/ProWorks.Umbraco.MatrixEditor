namespace ProWorks.Umbraco.MatrixEditor.PropertyEditors;

/// <summary>
/// Data type configuration for the Matrix property editor.
/// Property names map (camelCase) to the setting aliases registered in the backoffice manifest.
/// </summary>
public sealed class MatrixConfiguration
{
    public List<MatrixColumnConfiguration> Columns { get; set; } = [];

    /// <summary>Number of rows, or the starting number of rows when <see cref="ManageRows"/> is on.</summary>
    public int Rows { get; set; } = 2;

    public bool ManageRows { get; set; }

    /// <summary>0 means no lower limit.</summary>
    public int MinRows { get; set; }

    /// <summary>0 means no upper limit.</summary>
    public int MaxRows { get; set; }

    /// <summary>Editors can add their own text columns.</summary>
    public bool ManageColumns { get; set; }

    public bool ShowRowLabels { get; set; }

    /// <summary>Row labels are stored per row and editable by editors.</summary>
    public bool EditableRowLabels { get; set; }

    /// <summary>Row labels by position. Used as-is for fixed labels, or as starting labels when editable.</summary>
    public List<string?> RowLabels { get; set; } = [];

    /// <summary>Editors can add a caption and footnote.</summary>
    public bool AllowCaption { get; set; }
}

/// <summary>A column defined on the data type.</summary>
public sealed class MatrixColumnConfiguration
{
    public string Key { get; set; } = string.Empty;

    public string? Label { get; set; }

    /// <summary>text, textarea, number, currency, checkbox, date, dropdown or link.</summary>
    public string? Type { get; set; }

    public bool Required { get; set; }

    public bool Highlight { get; set; }

    public string? Placeholder { get; set; }

    /// <summary>start, center or end.</summary>
    public string? Align { get; set; }

    public string? DefaultValue { get; set; }

    public List<string>? Options { get; set; }

    /// <summary>ISO 4217 currency code, for currency columns.</summary>
    public string? Currency { get; set; }
}
