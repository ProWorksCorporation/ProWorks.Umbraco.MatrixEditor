using Moq;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixValueConverterTests
{
    private const string Json = """{"rows":[{"cells":{"product":"Arc","price":49}}]}""";

    private static IPublishedPropertyType PropertyType(string editorAlias = MatrixConstants.PropertyEditorAlias)
    {
        var dataType = new PublishedDataType(1, editorAlias, MatrixConstants.PropertyEditorUiAlias, new Lazy<object?>(PriceList));
        var mock = new Mock<IPublishedPropertyType>();
        mock.SetupGet(p => p.EditorAlias).Returns(editorAlias);
        mock.SetupGet(p => p.DataType).Returns(dataType);
        return mock.Object;
    }

    [Fact]
    public void Only_converts_matrix_properties()
    {
        var converter = new MatrixValueConverter();

        Assert.True(converter.IsConverter(PropertyType()));
        Assert.False(converter.IsConverter(PropertyType("Umbraco.TextBox")));
    }

    [Fact]
    public void Converts_stored_json_to_a_typed_matrix()
    {
        var converter = new MatrixValueConverter();
        var propertyType = PropertyType();
        var owner = Mock.Of<IPublishedElement>();

        object? inter = converter.ConvertSourceToIntermediate(owner, propertyType, Json, false);
        var matrix = Assert.IsType<Matrix>(converter.ConvertIntermediateToObject(owner, propertyType, PropertyCacheLevel.Element, inter, false));

        Assert.Equal(49m, matrix[0, "Price"]!.Value);
    }

    [Fact]
    public void Delivery_api_output_has_columns_and_cells_keyed_by_column()
    {
        var converter = new MatrixValueConverter();
        var propertyType = PropertyType();
        var owner = Mock.Of<IPublishedElement>();
        object? inter = converter.ConvertSourceToIntermediate(owner, propertyType, Json, false);

        var api = Assert.IsType<MatrixDeliveryApiValue>(converter.ConvertIntermediateToDeliveryApiObject(owner, propertyType, PropertyCacheLevel.Element, inter, false, false));

        Assert.Equal("currency", api.Columns.Single(c => c.Key == "price").Type);
        Assert.Equal(49m, api.Rows[0].Cells["price"]);
    }

    [Fact]
    public void IsValue_is_false_for_an_empty_matrix()
    {
        var converter = new MatrixValueConverter();

        Assert.False(converter.IsValue("""{"rows":[{"cells":{"product":""}}]}""", PropertyValueLevel.Source));
        Assert.True(converter.IsValue(Json, PropertyValueLevel.Source));
    }
}
