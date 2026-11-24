using ProWorks.Umbraco.MatrixEditor.Search;
using static ProWorks.Umbraco.MatrixEditor.Tests.Unit.TestSupport.MatrixTestData;

namespace ProWorks.Umbraco.MatrixEditor.Tests.Unit;

public class MatrixPropertyIndexValueFactoryTests
{
    [Fact]
    public void ToText_flattens_caption_headings_labels_cells_and_footnote()
    {
        string text = MatrixPropertyIndexValueFactory.ToText(Value("""
            {"caption":"Lamps","footnote":"Excludes shipping","columns":[{"key":"e1","label":"Region"}],
             "rows":[{"label":"Row A","cells":{"product":"Arc lamp","price":49,"stock":true,"e1":"EU"}}]}
            """));

        Assert.Equal("Lamps Region Row A Arc lamp 49 EU Excludes shipping", text);
    }
}
