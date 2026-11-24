using ProWorks.Umbraco.MatrixEditor.PropertyEditors;
using ProWorks.Umbraco.MatrixEditor.Serialization;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport;

internal static class MatrixTestData
{
    public static MatrixColumnConfiguration Column(string key, string type = "text", string? label = null) =>
        new() { Key = key, Label = label ?? key, Type = type };

    public static MatrixConfiguration PriceList() => new()
    {
        Columns =
        [
            new() { Key = "product", Label = "Product", Type = "text", Required = true },
            new() { Key = "size", Label = "Size", Type = "dropdown", Options = ["Small", "Medium", "Large"] },
            new() { Key = "price", Label = "Price", Type = "currency", Currency = "USD" },
            new() { Key = "qty", Label = "Qty", Type = "number" },
            new() { Key = "stock", Label = "In stock", Type = "checkbox" },
            new() { Key = "from", Label = "Available from", Type = "date" },
            new() { Key = "sheet", Label = "Spec sheet", Type = "link" },
            new() { Key = "notes", Label = "Notes", Type = "textarea" },
        ],
        Rows = 1,
        ManageRows = true,
    };

    public static MatrixStoredValue Value(string json) =>
        MatrixStoredValue.Parse(json) ?? throw new InvalidOperationException("Test JSON did not parse.");
}
