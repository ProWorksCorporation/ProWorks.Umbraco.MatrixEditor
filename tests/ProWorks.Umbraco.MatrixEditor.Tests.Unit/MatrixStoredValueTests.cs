using System.Text.Json;
using System.Text.Json.Nodes;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixStoredValueTests
{
    private const string Json = """{"caption":"Lamps","rows":[{"cells":{"product":"Arc","price":49}}]}""";

    [Fact]
    public void Parse_reads_a_json_string()
    {
        MatrixStoredValue? value = MatrixStoredValue.Parse(Json);

        Assert.NotNull(value);
        Assert.Equal("Lamps", value.Caption);
        Assert.Single(value.Rows);
        Assert.Equal(49, value.Rows[0].Cells["price"].GetInt32());
    }

    [Fact]
    public void Parse_reads_a_JsonNode_and_a_JsonElement()
    {
        Assert.NotNull(MatrixStoredValue.Parse(JsonNode.Parse(Json)));
        Assert.NotNull(MatrixStoredValue.Parse(JsonDocument.Parse(Json).RootElement));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not json")]
    [InlineData("[1,2,3]")]
    public void Parse_returns_null_for_empty_or_unreadable_input(string? input) =>
        Assert.Null(MatrixStoredValue.Parse(input));

    [Fact]
    public void HasContent_ignores_empty_strings_nulls_and_unticked_checkboxes()
    {
        var empty = MatrixStoredValue.Parse("""{"rows":[{"cells":{"a":"","b":null,"c":false,"d":"  "}}]}""")!;
        var ticked = MatrixStoredValue.Parse("""{"rows":[{"cells":{"c":true}}]}""")!;

        Assert.False(empty.HasContent());
        Assert.True(ticked.HasContent());
    }

    [Fact]
    public void Serialize_omits_null_properties()
    {
        var json = MatrixStoredValue.Parse("""{"rows":[{"cells":{"a":"x"}}]}""")!.Serialize();

        Assert.DoesNotContain("caption", json);
        Assert.DoesNotContain("columns", json);
    }
}
