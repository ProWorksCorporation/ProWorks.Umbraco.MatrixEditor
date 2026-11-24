using System.Globalization;
using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixCellFormatTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    private static MatrixCell Cell(string type, string json, string? currency = null)
    {
        var column = Column("c", type);
        column.Currency = currency;
        var matrix = MatrixFactory.Create(
            new MatrixConfiguration { Columns = [column], ManageRows = true },
            Value("{\"rows\":[{\"cells\":{\"c\":" + json + "}}]}"));
        return matrix.Rows[0].Cells[0];
    }

    [Fact]
    public void Currency_uses_the_display_culture_and_the_column_currency()
    {
        Assert.Equal("$1,234.50", Cell("currency", "1234.5", "USD").Format(EnUs));
        Assert.Equal("€1,234.50", Cell("currency", "1234.5", "EUR").Format(EnUs));
    }

    [Fact]
    public void Numbers_drop_trailing_zeros()
    {
        Assert.Equal("1,234.5", Cell("number", "1234.50").Format(EnUs));
        Assert.Equal("3", Cell("number", "3").Format(EnUs));
    }

    [Fact]
    public void Dates_use_the_given_format()
    {
        MatrixCell cell = Cell("date", "\"2026-01-15\"");

        Assert.Equal("1/15/2026", cell.Format(EnUs));
        Assert.Equal("15 Jan 2026", cell.Format(EnUs, "d MMM yyyy"));
    }

    [Fact]
    public void Checkboxes_use_the_given_true_and_false_text()
    {
        Assert.Equal("Yes", Cell("checkbox", "true").Format(EnUs));
        Assert.Equal("Included", Cell("checkbox", "true").Format(EnUs, trueText: "Included"));
    }

    [Fact]
    public void Invalid_values_format_as_their_raw_text()
    {
        Assert.Equal("abc", Cell("number", "\"abc\"").Format(EnUs));
    }
}
