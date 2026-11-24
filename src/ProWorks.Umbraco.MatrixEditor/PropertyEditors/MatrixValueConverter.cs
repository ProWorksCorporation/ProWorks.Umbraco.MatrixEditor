using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PropertyEditors.DeliveryApi;
using ProWorks.Umbraco.MatrixEditor.Models;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.PropertyEditors;

/// <summary>
/// Converts stored Matrix JSON into a typed <see cref="Matrix"/> for Razor views,
/// and into <see cref="MatrixDeliveryApiValue"/> for the Delivery API.
/// </summary>
public sealed class MatrixValueConverter : PropertyValueConverterBase, IDeliveryApiPropertyValueConverter
{
    public override bool IsConverter(IPublishedPropertyType propertyType)
        => propertyType.EditorAlias == MatrixConstants.PropertyEditorAlias;

    public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(Matrix);

    public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

    public override bool? IsValue(object? value, PropertyValueLevel level) => level switch
    {
        PropertyValueLevel.Source => MatrixStoredValue.Parse(value)?.HasContent() == true,
        PropertyValueLevel.Object => value is Matrix { HasValues: true },
        _ => base.IsValue(value, level),
    };

    public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
        => MatrixStoredValue.Parse(source);

    public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
        => MatrixFactory.Create(propertyType.DataType.ConfigurationAs<MatrixConfiguration>(), inter as MatrixStoredValue);

    public PropertyCacheLevel GetDeliveryApiPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

    public Type GetDeliveryApiPropertyValueType(IPublishedPropertyType propertyType) => typeof(MatrixDeliveryApiValue);

    public object? ConvertIntermediateToDeliveryApiObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview, bool expanding)
    {
        Matrix matrix = MatrixFactory.Create(propertyType.DataType.ConfigurationAs<MatrixConfiguration>(), inter as MatrixStoredValue);
        return matrix.HasValues ? MatrixDeliveryApiValue.From(matrix) : null;
    }
}
