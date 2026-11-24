using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixLookupTests
{
    private static Matrix Plans() => MatrixFactory.Create(
        new MatrixConfiguration
        {
            Columns = [Column("basic", "checkbox", "Basic"), Column("pro", "checkbox", "Pro")],
            Rows = 2,
            ShowRowLabels = true,
            RowLabels = ["Custom domain", "SSO"],
        },
        Value("""{"rows":[{"cells":{"basic":true,"pro":true}},{"cells":{"pro":true}}]}"""));

    [Fact]
    public void Find_looks_up_by_row_label_and_column_label_case_insensitively()
    {
        Matrix plans = Plans();

        Assert.True(plans.Find("sso", "PRO")!.GetValue<bool>());
        Assert.False(plans.Find("SSO", "Basic")!.GetValue<bool>());
        Assert.Null(plans.Find("Missing", "Pro"));
    }

    [Fact]
    public void Columns_can_be_found_by_key_or_label()
    {
        Matrix plans = Plans();

        Assert.Same(plans.GetColumn("pro"), plans.GetColumn("Pro"));
        Assert.Equal(2, plans.GetColumnCells("basic").Count());
        Assert.Empty(plans.GetColumnCells("nope"));
    }

    [Fact]
    public void Indexers_return_null_when_out_of_range()
    {
        Matrix plans = Plans();

        Assert.Null(plans[5, 0]);
        Assert.Null(plans[0, 9]);
        Assert.Null(plans[-1, "pro"]);
    }

    [Fact]
    public void ToDictionaries_keys_by_label_and_survives_duplicate_labels()
    {
        Matrix matrix = MatrixFactory.Create(
            new MatrixConfiguration { Columns = [Column("a", label: "Name"), Column("b", label: "name")], ManageRows = true },
            Value("""{"rows":[{"cells":{"a":"first","b":"second"}}]}"""));

        IReadOnlyDictionary<string, object?> row = Assert.Single(matrix.ToDictionaries());
        Assert.Equal("first", row["Name"]);
        Assert.Single(row);
    }
}
