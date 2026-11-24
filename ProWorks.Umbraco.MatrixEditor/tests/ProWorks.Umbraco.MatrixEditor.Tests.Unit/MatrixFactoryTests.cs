using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixFactoryTests
{
    [Fact]
    public void Create_reads_each_column_type_as_its_typed_value()
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), Value("""
            {"rows":[{"cells":{"product":"Arc","size":"Small","price":49.5,"qty":"3","stock":true,"from":"2026-01-15","sheet":"/specs/arc","notes":"Two\nlines"}}]}
            """));

        MatrixRow row = matrix.Rows[0];
        Assert.Equal("Arc", row["product"]!.Value);
        Assert.Equal("Small", row["size"]!.Value);
        Assert.Equal(49.5m, row["price"]!.Value);
        Assert.Equal(3m, row["qty"]!.Value);
        Assert.Equal(true, row["stock"]!.Value);
        Assert.Equal(new DateOnly(2026, 1, 15), row["from"]!.Value);
        Assert.Equal("/specs/arc", row["sheet"]!.Value);
        Assert.All(row.Cells, c => Assert.Null(c.Error));
    }

    [Theory]
    [InlineData("qty", "\"abc\"", "must be a number")]
    [InlineData("from", "\"2026-13-45\"", "must be a valid date")]
    [InlineData("size", "\"Huge\"", "must be one of the listed options")]
    [InlineData("sheet", "\"javascript:alert(1)\"", "must be a URL starting with https://, /, mailto: or tel:")]
    public void Create_flags_invalid_values_and_keeps_the_raw_text(string key, string json, string error)
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), Value("{\"rows\":[{\"cells\":{\"product\":\"Arc\",\"" + key + "\":" + json + "}}]}"));

        MatrixCell cell = matrix.Rows[0][key]!;
        Assert.Null(cell.Value);
        Assert.Equal(error, cell.Error);
        Assert.NotNull(cell.RawText);
    }

    [Fact]
    public void Create_flags_a_required_cell_that_is_empty()
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), Value("""{"rows":[{"cells":{"price":10}}]}"""));

        Assert.Equal("is required", matrix.Rows[0]["product"]!.Error);
    }

    [Theory]
    [InlineData("yes")]
    [InlineData("X")]
    [InlineData("1")]
    [InlineData("true")]
    public void Create_treats_common_truthy_text_as_a_ticked_checkbox(string text)
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), Value("{\"rows\":[{\"cells\":{\"product\":\"A\",\"stock\":\"" + text + "\"}}]}"));

        Assert.Equal(true, matrix.Rows[0]["stock"]!.Value);
    }

    [Fact]
    public void Fixed_matrices_always_expose_the_configured_row_count()
    {
        var config = new MatrixConfiguration { Columns = [Column("a")], Rows = 3, ManageRows = false };

        Matrix matrix = MatrixFactory.Create(config, Value("""{"rows":[{"cells":{"a":"x"}}]}"""));

        Assert.Equal(3, matrix.Rows.Count);
        Assert.False(matrix.Rows[2].HasValues);
    }

    [Fact]
    public void Managed_matrices_expose_the_saved_rows()
    {
        var config = new MatrixConfiguration { Columns = [Column("a")], Rows = 1, ManageRows = true };

        Matrix matrix = MatrixFactory.Create(config, Value("""{"rows":[{"cells":{"a":"1"}},{"cells":{"a":"2"}},{"cells":{"a":"3"}}]}"""));

        Assert.Equal(3, matrix.Rows.Count);
    }

    [Fact]
    public void Cells_for_removed_columns_are_ignored_and_new_columns_are_empty()
    {
        var config = new MatrixConfiguration { Columns = [Column("kept"), Column("added")], ManageRows = true };

        Matrix matrix = MatrixFactory.Create(config, Value("""{"rows":[{"cells":{"kept":"k","removed":"r"}}]}"""));

        Assert.Equal(2, matrix.Columns.Count);
        Assert.Equal("k", matrix[0, "kept"]!.Value);
        Assert.False(matrix[0, "added"]!.HasValue);
        Assert.Null(matrix[0, "removed"]);
    }

    [Fact]
    public void Editor_columns_are_only_included_when_the_data_type_allows_them()
    {
        const string json = """{"columns":[{"key":"e1","label":"Region"}],"rows":[{"cells":{"a":"x","e1":"EU"}}]}""";
        var allowed = new MatrixConfiguration { Columns = [Column("a")], ManageRows = true, ManageColumns = true };
        var notAllowed = new MatrixConfiguration { Columns = [Column("a")], ManageRows = true };

        Matrix withColumns = MatrixFactory.Create(allowed, Value(json));
        Matrix without = MatrixFactory.Create(notAllowed, Value(json));

        Assert.Equal("EU", withColumns[0, "Region"]!.Value);
        Assert.True(withColumns.GetColumn("Region")!.IsEditorDefined);
        Assert.Single(without.Columns);
    }

    [Fact]
    public void Row_labels_come_from_the_data_type_unless_editors_can_edit_them()
    {
        const string json = """{"rows":[{"label":"Typed","cells":{"a":"x"}}]}""";
        var fixedLabels = new MatrixConfiguration { Columns = [Column("a")], ManageRows = true, ShowRowLabels = true, RowLabels = ["Configured"] };
        var editable = new MatrixConfiguration { Columns = [Column("a")], ManageRows = true, ShowRowLabels = true, EditableRowLabels = true, RowLabels = ["Configured"] };

        Assert.Equal("Configured", MatrixFactory.Create(fixedLabels, Value(json)).Rows[0].Label);
        Assert.Equal("Typed", MatrixFactory.Create(editable, Value(json)).Rows[0].Label);
    }

    [Fact]
    public void Alignment_defaults_to_end_for_numbers_and_center_for_checkboxes()
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), null);

        Assert.Equal(MatrixAlignment.End, matrix.GetColumn("price")!.Alignment);
        Assert.Equal(MatrixAlignment.Center, matrix.GetColumn("stock")!.Alignment);
        Assert.Equal(MatrixAlignment.Start, matrix.GetColumn("product")!.Alignment);
    }

    [Fact]
    public void An_empty_value_gives_columns_but_no_rows()
    {
        Matrix matrix = MatrixFactory.Create(PriceList(), Value("""{"rows":[{"cells":{"product":""}}]}"""));

        Assert.Empty(matrix.Rows);
        Assert.False(matrix.HasValues);
        Assert.Equal(8, matrix.Columns.Count);
    }
}
