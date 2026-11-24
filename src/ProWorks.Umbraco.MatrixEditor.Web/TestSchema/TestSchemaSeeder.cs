using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;

namespace ProWorks.Umbraco.MatrixEditor.Web.TestSchema;

public class TestSchemaSeeder(
    IDataTypeService dataTypeService, IContentTypeService contentTypeService, IContentService contentService,
    ITemplateService templateService, PropertyEditorCollection editors, IConfigurationEditorJsonSerializer serializer,
    IShortStringHelper shortStringHelper) : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (contentTypeService.Get("productPage") is not null) return;
        var userKey = Constants.Security.SuperUserKey;

        async Task<IDataType> DataType(string name, Dictionary<string, object> config)
        {
            var dt = new DataType(editors["ProWorks.Umbraco.MatrixEditor"], serializer)
            {
                Name = name, EditorUiAlias = "ProWorks.Umbraco.MatrixEditor.PropertyEditorUi",
                ConfigurationData = config, DatabaseType = ValueStorageType.Ntext,
            };
            return (await dataTypeService.CreateAsync(dt, userKey)).Result;
        }

        var prices = await DataType("Price list", new()
        {
            ["columns"] = new object[]
            {
                new { key = "product", label = "Product", type = "text", required = true },
                new { key = "size", label = "Size", type = "dropdown", options = new[] { "Small", "Medium", "Large" } },
                new { key = "price", label = "Price", type = "currency", currency = "USD" },
                new { key = "stock", label = "In stock", type = "checkbox", defaultValue = "true" },
                new { key = "from", label = "Available from", type = "date" },
                new { key = "sheet", label = "Spec sheet", type = "link" },
            },
            ["rows"] = 1, ["manageRows"] = true, ["maxRows"] = 20, ["allowCaption"] = true,
        });
        var plans = await DataType("Plan comparison", new()
        {
            ["columns"] = new object[]
            {
                new { key = "basic", label = "Basic", type = "checkbox" },
                new { key = "pro", label = "Pro", type = "checkbox", highlight = true },
                new { key = "business", label = "Business", type = "checkbox" },
            },
            ["rows"] = 4, ["showRowLabels"] = true,
            ["rowLabels"] = new[] { "Custom domain", "Single sign-on", "Priority support", "Audit log" },
            ["allowCaption"] = true,
        });

        var tpl = await templateService.CreateAsync("Product Page", "productPage", System.IO.File.ReadAllText("Views/productPage.cshtml"), userKey);
        var ct = new ContentType(shortStringHelper, -1) { Alias = "productPage", Name = "Product Page", AllowedAsRoot = true, Icon = "icon-grid" };
        ct.AddPropertyGroup("content", "Content");
        ct.AddPropertyType(new PropertyType(shortStringHelper, prices, "prices") { Name = "Prices", Mandatory = true }, "content");
        ct.AddPropertyType(new PropertyType(shortStringHelper, plans, "plans") { Name = "Plans" }, "content");
        ct.AllowedTemplates = [tpl.Result!];
        ct.SetDefaultTemplate(tpl.Result);
        await contentTypeService.CreateAsync(ct, userKey);

        var c = contentService.Create("Product range", -1, "productPage");
        c.SetValue("prices", """{"caption":"Desk lamps","footnote":"Prices exclude shipping. Free returns within 30 days.","rows":[{"cells":{"product":"Arc desk lamp","size":"Small","price":49,"stock":true,"from":"2026-01-15","sheet":"/specs/arc"}},{"cells":{"product":"Arc desk lamp","size":"Large","price":79.5,"stock":true,"from":"2026-01-15","sheet":"/specs/arc"}},{"cells":{"product":"Halo floor lamp","size":"Medium","price":189,"stock":false,"from":"2026-03-01","sheet":"https://example.com/halo.pdf"}},{"cells":{"product":"Pebble clip light","size":"Small","price":24.99,"stock":true,"from":"2025-11-20"}}]}""");
        c.SetValue("plans", """{"caption":"Compare plans","rows":[{"cells":{"basic":true,"pro":true,"business":true}},{"cells":{"pro":true,"business":true}},{"cells":{"business":true}},{"cells":{"pro":true,"business":true}}]}""");
        contentService.Save(c);
        contentService.Publish(c, ["*"]);
    }
}
