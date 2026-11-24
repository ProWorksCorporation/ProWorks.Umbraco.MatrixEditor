using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using ProWorks.Umbraco.MatrixEditor.Models;

namespace ProWorks.Umbraco.MatrixEditor.TagHelpers;

/// <summary>
/// Renders a <see cref="Matrix"/> as an accessible HTML table.
/// <code>
/// @addTagHelper *, ProWorks.Umbraco.MatrixEditor
/// &lt;matrix-table matrix="@Model.Sizes" /&gt;
/// </code>
/// </summary>
[HtmlTargetElement("matrix-table", TagStructure = TagStructure.NormalOrSelfClosing)]
public sealed class MatrixTableTagHelper : TagHelper
{
    private const string StylesheetPath = "/App_Plugins/ProWorks.Umbraco.MatrixEditor/matrix-table.css";
    private const string StylesheetFlag = "__MatrixTableStylesheet";
    private const string CounterKey = "__MatrixTableCounter";

    private readonly HtmlEncoder _encoder;

    public MatrixTableTagHelper(HtmlEncoder encoder) => _encoder = encoder;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext? ViewContext { get; set; }

    /// <summary>The matrix to render.</summary>
    [HtmlAttributeName("matrix")]
    public Matrix? Matrix { get; set; }

    /// <summary>Caption (table title). Overrides the caption the editor entered.</summary>
    [HtmlAttributeName("caption")]
    public string? Caption { get; set; }

    /// <summary>Hide the caption visually while keeping it for screen readers. Default false.</summary>
    [HtmlAttributeName("caption-visually-hidden")]
    public bool CaptionVisuallyHidden { get; set; }

    /// <summary>Stack rows as cards on narrow screens, keeping table semantics. Default true.</summary>
    [HtmlAttributeName("stack-on-mobile")]
    public bool StackOnMobile { get; set; } = true;

    /// <summary>Add a link to the default stylesheet (once per page). Set false to use your own CSS. Default true.</summary>
    [HtmlAttributeName("include-styles")]
    public bool IncludeStyles { get; set; } = true;

    /// <summary>Show checkbox cells as ✓ and ✗ (with "Yes"/"No" text for screen readers). Default true.</summary>
    [HtmlAttributeName("checkmarks")]
    public bool Checkmarks { get; set; } = true;

    [HtmlAttributeName("true-text")]
    public string TrueText { get; set; } = "Yes";

    [HtmlAttributeName("false-text")]
    public string FalseText { get; set; } = "No";

    /// <summary>.NET date format for date cells, for example "d MMM yyyy". Defaults to the culture's short date.</summary>
    [HtmlAttributeName("date-format")]
    public string? DateFormat { get; set; }

    /// <summary>Culture for numbers, currency and dates. Defaults to the current culture.</summary>
    [HtmlAttributeName("culture")]
    public CultureInfo? Culture { get; set; }

    /// <summary>Badge text shown in highlighted column headings, for example "Recommended".</summary>
    [HtmlAttributeName("highlight-label")]
    public string? HighlightLabel { get; set; }

    /// <summary>Text for empty cells. Default empty.</summary>
    [HtmlAttributeName("empty-text")]
    public string? EmptyText { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (Matrix is not { HasValues: true } matrix)
        {
            output.SuppressOutput();
            return;
        }

        CultureInfo culture = Culture ?? CultureInfo.CurrentCulture;
        string id = NextId();
        string? caption = string.IsNullOrWhiteSpace(Caption) ? matrix.Caption : Caption;
        bool rowHeaders = matrix.ShowRowLabels;
        bool columnHeaders = matrix.HasColumnLabels;

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        string classes = "matrix-table" + (StackOnMobile ? " matrix-table--stack" : string.Empty);
        output.Attributes.SetAttribute("class", MergeClass(output, classes));
        output.Attributes.SetAttribute("id", id);

        var html = output.Content;
        if (IncludeStyles && ViewContext?.HttpContext.Items.TryAdd(StylesheetFlag, true) == true)
        {
            output.PreElement.AppendHtml($"<link rel=\"stylesheet\" href=\"{StylesheetPath}\">");
        }

        // Explicit ARIA roles keep table semantics when CSS changes display for stacking.
        string Role(string role) => StackOnMobile ? $" role=\"{role}\"" : string.Empty;

        // A scrollable region needs a name and keyboard focus to be accessible.
        html.AppendHtml(caption is null
            ? "<div class=\"matrix-table__scroll\">"
            : $"<div class=\"matrix-table__scroll\" role=\"region\" aria-labelledby=\"{id}-caption\" tabindex=\"0\">");

        string describedBy = matrix.Footnote is null ? string.Empty : $" aria-describedby=\"{id}-note\"";
        html.AppendHtml($"<table class=\"matrix-table__table\"{Role("table")}{describedBy}>");

        if (caption is not null)
        {
            string captionClass = CaptionVisuallyHidden ? "matrix-table__caption matrix-table__sr" : "matrix-table__caption";
            html.AppendHtml($"<caption id=\"{id}-caption\" class=\"{captionClass}\">{Encode(caption)}</caption>");
        }

        if (columnHeaders)
        {
            html.AppendHtml($"<thead{Role("rowgroup")}><tr{Role("row")}>");
            if (rowHeaders)
            {
                html.AppendHtml($"<td class=\"matrix-table__corner\"{Role("cell")}></td>");
            }

            foreach (MatrixColumn column in matrix.Columns)
            {
                html.AppendHtml($"<th scope=\"col\" class=\"{ColumnClass(column)}\"{Role("columnheader")}>{Encode(column.Label)}");
                if (column.IsHighlighted && !string.IsNullOrWhiteSpace(HighlightLabel))
                {
                    html.AppendHtml($" <span class=\"matrix-table__badge\">{Encode(HighlightLabel)}</span>");
                }

                html.AppendHtml("</th>");
            }

            html.AppendHtml("</tr></thead>");
        }

        html.AppendHtml($"<tbody{Role("rowgroup")}>");
        foreach (MatrixRow row in matrix.Rows)
        {
            html.AppendHtml($"<tr{Role("row")}>");
            if (rowHeaders)
            {
                html.AppendHtml($"<th scope=\"row\" class=\"matrix-table__row-label\"{Role("rowheader")}>{Encode(row.Label ?? string.Empty)}</th>");
            }

            foreach (MatrixCell cell in row.Cells)
            {
                string label = columnHeaders && !string.IsNullOrWhiteSpace(cell.Column.Label)
                    ? $" data-label=\"{Encode(cell.Column.Label)}\""
                    : string.Empty;
                html.AppendHtml($"<td class=\"{ColumnClass(cell.Column)} matrix-table__cell--{cell.Column.Type.ToString().ToLowerInvariant()}\"{label}{Role("cell")}>");
                html.AppendHtml(RenderCell(cell, culture));
                html.AppendHtml("</td>");
            }

            html.AppendHtml("</tr>");
        }

        html.AppendHtml("</tbody></table></div>");

        if (matrix.Footnote is not null)
        {
            html.AppendHtml($"<p id=\"{id}-note\" class=\"matrix-table__footnote\">{EncodeMultiline(matrix.Footnote)}</p>");
        }
    }

    private string RenderCell(MatrixCell cell, CultureInfo culture)
    {
        if (cell.Column.Type == MatrixColumnType.Checkbox && Checkmarks)
        {
            bool ticked = cell.Value is true;
            string mark = ticked ? "✓" : "✗";
            string state = ticked ? "yes" : "no";
            return $"<span class=\"matrix-table__mark matrix-table__mark--{state}\" aria-hidden=\"true\">{mark}</span><span class=\"matrix-table__sr\">{Encode(ticked ? TrueText : FalseText)}</span>";
        }

        if (!cell.HasValue && cell.RawText is null && cell.Column.Type != MatrixColumnType.Checkbox)
        {
            return Encode(EmptyText ?? string.Empty);
        }

        string text = cell.Format(culture, DateFormat, TrueText, FalseText);
        return cell.Column.Type switch
        {
            MatrixColumnType.Link when cell.Value is string url => $"<a href=\"{Encode(url)}\">{Encode(DisplayUrl(url))}</a>",
            MatrixColumnType.Textarea => EncodeMultiline(text),
            MatrixColumnType.Date when cell.Value is DateOnly date => $"<time datetime=\"{date:yyyy-MM-dd}\">{Encode(text)}</time>",
            _ => Encode(text),
        };
    }

    private static string DisplayUrl(string url) =>
        url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ? url[7..]
        : url.StartsWith("tel:", StringComparison.OrdinalIgnoreCase) ? url[4..]
        : url.Replace("https://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("http://", string.Empty, StringComparison.OrdinalIgnoreCase)
            .TrimEnd('/');

    private static string ColumnClass(MatrixColumn column)
    {
        string classes = "matrix-table__col--" + column.Alignment.ToString().ToLowerInvariant();
        return column.IsHighlighted ? classes + " matrix-table__col--highlight" : classes;
    }

    private string NextId()
    {
        int counter = 1;
        if (ViewContext?.HttpContext.Items is { } items)
        {
            counter = items[CounterKey] is int current ? current + 1 : 1;
            items[CounterKey] = counter;
        }

        return $"matrix-table-{counter}";
    }

    private static string MergeClass(TagHelperOutput output, string classes) =>
        output.Attributes.TryGetAttribute("class", out TagHelperAttribute? existing) && existing.Value is not null
            ? $"{classes} {existing.Value}"
            : classes;

    private string Encode(string value) => _encoder.Encode(value);

    private string EncodeMultiline(string value) =>
        string.Join("<br>", value.Replace("\r\n", "\n").Split('\n').Select(Encode));
}
