using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.TagHelpers;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixTableTagHelperTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    private static Matrix PriceMatrix() => MatrixFactory.Create(PriceList(), Value("""
        {"caption":"Lamps","footnote":"Excludes shipping","rows":[{"cells":{"product":"Arc <b>lamp</b>","price":49,"stock":true,"from":"2026-01-15","sheet":"https://example.com/arc.pdf","notes":"Line 1\nLine 2"}}]}
        """));

    private static string Render(MatrixTableTagHelper helper, ViewContext? viewContext = null, string? cssClass = null)
    {
        var attributes = new TagHelperAttributeList();
        if (cssClass is not null)
        {
            attributes.Add("class", cssClass);
        }

        helper.ViewContext = viewContext;
        var context = new TagHelperContext(attributes, new Dictionary<object, object>(), "test");
        var output = new TagHelperOutput("matrix-table", attributes, (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
        helper.Process(context, output);

        using var writer = new StringWriter();
        output.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    [Fact]
    public void Renders_a_semantic_table_with_caption_headers_and_footnote()
    {
        string html = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix(), Culture = EnUs });

        Assert.Contains("<caption id=\"matrix-table-1-caption\" class=\"matrix-table__caption\">Lamps</caption>", html);
        Assert.Contains("<th scope=\"col\"", html);
        Assert.Contains("data-label=\"Price\"", html);
        Assert.Contains("$49.00", html);
        Assert.Contains("<time datetime=\"2026-01-15\">", html);
        Assert.Contains("<a href=\"https://example.com/arc.pdf\">example.com/arc.pdf</a>", html);
        Assert.Contains("Line 1<br>Line 2", html);
        Assert.Contains("aria-describedby=\"matrix-table-1-note\"", html);
        Assert.Contains("Excludes shipping</p>", html);
    }

    [Fact]
    public void Encodes_cell_text()
    {
        string html = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix() });

        Assert.DoesNotContain("<b>lamp</b>", html);
        Assert.Contains("&lt;b&gt;lamp&lt;/b&gt;", html);
    }

    [Fact]
    public void Checkboxes_render_marks_with_screen_reader_text()
    {
        string html = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix() });

        Assert.Contains("aria-hidden=\"true\">✓</span><span class=\"matrix-table__sr\">Yes</span>", html);
    }

    [Fact]
    public void Stacking_adds_explicit_table_roles_and_can_be_turned_off()
    {
        string stacked = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix() });
        string plain = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix(), StackOnMobile = false });

        Assert.Contains("matrix-table--stack", stacked);
        Assert.Contains("role=\"cell\"", stacked);
        Assert.DoesNotContain("role=\"cell\"", plain);
    }

    [Fact]
    public void Outputs_nothing_for_an_empty_matrix()
    {
        Matrix empty = MatrixFactory.Create(PriceList(), null);

        Assert.Equal(string.Empty, Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = empty }));
        Assert.Equal(string.Empty, Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = null }));
    }

    [Fact]
    public void Links_the_stylesheet_once_per_request_and_keeps_extra_classes()
    {
        var viewContext = new ViewContext { HttpContext = new DefaultHttpContext() };

        string first = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix() }, viewContext, "my-table");
        string second = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = PriceMatrix() }, viewContext);

        Assert.Contains("/App_Plugins/ProWorks.Umbraco.MatrixEditor/matrix-table.css", first);
        Assert.DoesNotContain("matrix-table.css", second);
        Assert.Contains("class=\"matrix-table matrix-table--stack my-table\"", first);
        Assert.Contains("id=\"matrix-table-2\"", second);
    }

    [Fact]
    public void Highlighted_columns_get_the_badge()
    {
        var config = new MatrixConfiguration { Columns = [new() { Key = "pro", Label = "Pro", Type = "checkbox", Highlight = true }], ManageRows = true };
        Matrix matrix = MatrixFactory.Create(config, Value("""{"rows":[{"cells":{"pro":true}}]}"""));

        string html = Render(new MatrixTableTagHelper(HtmlEncoder.Default) { Matrix = matrix, HighlightLabel = "Most popular" });

        Assert.Contains("matrix-table__col--highlight", html);
        Assert.Contains("<span class=\"matrix-table__badge\">Most popular</span>", html);
    }
}
