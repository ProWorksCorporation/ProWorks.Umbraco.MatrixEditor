using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.Search;

namespace ProWorks.Umbraco.MatrixEditor.PropertyEditors;

/// <summary>
/// Server-side schema for the Matrix property editor. See <see cref="Serialization.MatrixStoredValue"/> for the stored JSON.
/// </summary>
[DataEditor(MatrixConstants.PropertyEditorAlias, ValueType = ValueTypes.Json, ValueEditorIsReusable = true)]
public sealed class MatrixPropertyEditor : DataEditor
{
    private readonly IIOHelper _ioHelper;

    public MatrixPropertyEditor(IDataValueEditorFactory dataValueEditorFactory, IIOHelper ioHelper)
        : base(dataValueEditorFactory)
    {
        _ioHelper = ioHelper;
        SupportsReadOnly = true;
    }

    public override IPropertyIndexValueFactory PropertyIndexValueFactory { get; } = new MatrixPropertyIndexValueFactory();

    protected override IConfigurationEditor CreateConfigurationEditor() => new MatrixConfigurationEditor(_ioHelper);

    protected override IDataValueEditor CreateValueEditor() =>
        DataValueEditorFactory.Create<MatrixDataValueEditor>(Attribute!);
}

internal sealed class MatrixConfigurationEditor : ConfigurationEditor<MatrixConfiguration>
{
    public MatrixConfigurationEditor(IIOHelper ioHelper)
        : base(ioHelper)
    {
    }
}
