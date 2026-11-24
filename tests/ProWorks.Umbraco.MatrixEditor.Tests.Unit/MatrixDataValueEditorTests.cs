using System.Text.Json.Nodes;
using Moq;
using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models.Editors;
using Umbraco.Cms.Core.Models.Validation;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Strings;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixDataValueEditorTests
{
    private static MatrixDataValueEditor CreateEditor(MatrixConfiguration config) =>
        new(
            Mock.Of<IShortStringHelper>(),
            Mock.Of<IJsonSerializer>(),
            Mock.Of<IIOHelper>(),
            new DataEditorAttribute(MatrixConstants.PropertyEditorAlias) { ValueType = ValueTypes.Json })
        {
            ConfigurationObject = config,
        };

    private static string[] Errors(MatrixConfiguration config, string json, bool required = false) =>
        CreateEditor(config)
            .Validate(JsonNode.Parse(json), required, null, PropertyValidationContext.Empty())
            .Select(r => r.ErrorMessage!)
            .ToArray();

    [Fact]
    public void FromEditor_drops_empty_cells_and_blank_captions()
    {
        var editor = CreateEditor(PriceList());
        var posted = JsonNode.Parse("""{"caption":" ","rows":[{"label":"","cells":{"product":"Arc","qty":null,"notes":"  ","stock":false}}],"columns":[]}""");

        var stored = editor.FromEditor(new ContentPropertyData(posted, PriceList()), null) as string;

        Assert.Equal("""{"rows":[{"cells":{"product":"Arc"}}]}""", stored);
    }

    [Fact]
    public void FromEditor_stores_nothing_for_an_empty_matrix()
    {
        var editor = CreateEditor(PriceList());

        Assert.Null(editor.FromEditor(new ContentPropertyData(JsonNode.Parse("""{"rows":[{"cells":{"product":""}}]}"""), PriceList()), null));
    }

    [Fact]
    public void Validate_reports_each_invalid_cell_by_row_and_column()
    {
        string[] errors = Errors(PriceList(), """{"rows":[{"cells":{"price":"abc","sheet":"nope"}}]}""");

        Assert.Contains("Row 1, Product: is required", errors);
        Assert.Contains("Row 1, Price: must be a number", errors);
        Assert.Contains("Row 1, Spec sheet: must be a URL starting with https://, /, mailto: or tel:", errors);
    }

    [Fact]
    public void Validate_ignores_rows_without_content()
    {
        Assert.Empty(Errors(PriceList(), """{"rows":[{"cells":{"product":"Arc"}},{"cells":{}}]}"""));
    }

    [Fact]
    public void Validate_enforces_min_and_max_rows()
    {
        var config = new MatrixConfiguration { Columns = [Column("a")], ManageRows = true, MinRows = 2, MaxRows = 3 };

        Assert.Contains("Needs at least 2 rows.", Errors(config, """{"rows":[{"cells":{"a":"x"}}]}"""));
        Assert.Contains("Can have at most 3 rows.", Errors(config, """{"rows":[{"cells":{"a":"1"}},{"cells":{"a":"2"}},{"cells":{"a":"3"}},{"cells":{"a":"4"}}]}"""));
    }

    [Fact]
    public void Required_validator_treats_an_all_empty_matrix_as_missing()
    {
        var editor = CreateEditor(PriceList());

        Assert.NotEmpty(editor.RequiredValidator.ValidateRequired("""{"rows":[{"cells":{"stock":false}}]}""", ValueTypes.Json));
        Assert.Empty(editor.RequiredValidator.ValidateRequired("""{"rows":[{"cells":{"product":"Arc"}}]}""", ValueTypes.Json));
    }
}
