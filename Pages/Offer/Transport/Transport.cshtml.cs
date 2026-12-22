using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamexBusinessPage.Pages.Transport;

[OutputCache(Duration = 3600, VaryByQueryKeys = new[] { "category" }, Tags = new[] { CatalogCache.PageTag })]
public class TransportModel : PageModel
{
    private readonly CatalogCache _catalogCache;

    public TransportModel(CatalogCache catalogCache)
    {
        _catalogCache = catalogCache;
    }

    public IReadOnlyList<TransportCategory> Categories { get; private set; } = Array.Empty<TransportCategory>();

    public IReadOnlyList<TransportCategory> FilteredCategories { get; private set; } = Array.Empty<TransportCategory>();

    public string? SelectedCategoryKey { get; private set; }

    /// <summary>
    /// The HDS section answers searches such as "usługi dźwigowe olkusz", so it
    /// shows on the full listing and on the HDS category, not on the others.
    /// </summary>
    public bool ShowHdsSection { get; private set; }

    public IReadOnlyList<CategoryLinkItem> CategoryLinks { get; private set; } = Array.Empty<CategoryLinkItem>();

    public string? SchemaJson { get; private set; }

    public void OnGet(string? category)
    {
        var catalog = _catalogCache.GetTransportCatalog();
        Categories = catalog.Categories;

        var selected = string.IsNullOrWhiteSpace(category)
            ? null
            : Categories.FirstOrDefault(item =>
                string.Equals(item.Key, category, StringComparison.OrdinalIgnoreCase));

        // See the services listing: an unknown key must not leave the sidebar
        // with nothing marked.
        SelectedCategoryKey = selected?.Key;
        FilteredCategories = selected is null ? Categories : new[] { selected };

        const string listUrl = "https://gamex-olkusz.pl/oferta/transport";
        ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(SiteMarkdown.TransportPath);

        var isHds = selected?.Key.Contains("HDS", StringComparison.OrdinalIgnoreCase) == true;
        ShowHdsSection = selected is null || isHds;

        if (isHds)
        {
            ViewData["Title"] = "Usługi HDS – transport z rozładunkiem żurawiem, Olkusz | GAMEX";
            ViewData["Description"] = "Transport z rozładunkiem HDS: palety, kręgi, studnie, krawężniki i stal odkładamy żurawiem tam, gdzie mają leżeć. GAMEX Olkusz – Małopolska, Śląsk, Świętokrzyskie.";
            ViewData["Keywords"] = "usługi HDS Olkusz, transport z HDS, rozładunek HDS, żuraw na samochodzie, usługi dźwigowe Olkusz, GAMEX";
            ViewData["CanonicalUrl"] = $"{listUrl}?category={Uri.EscapeDataString(selected!.Key)}";
        }
        else if (selected is not null)
        {
            ViewData["Title"] = $"{selected.DisplayName} – transport | GAMEX Olkusz";
            ViewData["Description"] = $"{selected.DisplayName} – GAMEX Olkusz. Własny tabor, realizacja na terenie województwa małopolskiego, śląskiego i świętokrzyskiego.";
            ViewData["Keywords"] = $"{selected.DisplayName.ToLowerInvariant()}, transport, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
            ViewData["CanonicalUrl"] = $"{listUrl}?category={Uri.EscapeDataString(selected.Key)}";
        }
        else
        {
            ViewData["Title"] = "Transport kruszyw, laweta i usługi HDS – Olkusz | GAMEX";
            ViewData["Description"] = "Transport kruszyw i ziemi, przewóz maszyn naczepą niskopodwoziową i lawetą oraz usługi HDS: rozładunek i podnoszenie żurawiem. GAMEX Olkusz, Małopolska i Śląsk.";
            ViewData["Keywords"] = "Gamex, Olkusz, transport materiałów, transport maszyn, HDS, laweta, niskopodwoziowy, wywrotka, Małopolska";
            ViewData["CanonicalUrl"] = listUrl;
        }

        CategoryLinks = CategoryFilterLinks.Build(
            Url,
            "/Offer/Transport/Transport",
            "Wszystkie opcje",
            Categories.Select(item => (item.Key, item.DisplayName)),
            SelectedCategoryKey);

        var baseUrl = "https://gamex-olkusz.pl";

        var localBusiness = SchemaFactory.GetLocalBusinessSchema(baseUrl);

        var breadcrumbSchema = new Dictionary<string, object?>
        {
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = new object[]
            {
                new Dictionary<string, object?>
                {
                    ["@type"] = "ListItem",
                    ["position"] = 1,
                    ["name"] = "Strona główna",
                    ["item"] = $"{baseUrl}/"
                },
                new Dictionary<string, object?>
                {
                    ["@type"] = "ListItem",
                    ["position"] = 2,
                    ["name"] = "Oferta",
                    ["item"] = $"{baseUrl}/oferta"
                },
                new Dictionary<string, object?>
                {
                    ["@type"] = "ListItem",
                    ["position"] = 3,
                    ["name"] = "Transport",
                    ["item"] = $"{baseUrl}/oferta/transport"
                }
            }
        };

        var transportListSchema = new Dictionary<string, object?>
        {
            ["@type"] = "ItemList",
            ["name"] = "Transport materiałów i maszyn Gamex Olkusz",
            ["itemListElement"] = FilteredCategories
                .SelectMany(transportCategory => transportCategory.Transports)
                .Select((transport, index) =>
                {
                    var transportServiceItem = new Dictionary<string, object?>
                    {
                        ["@type"] = "Service",
                        ["name"] = transport.Vehicle,
                        ["description"] = transport.Description,
                        ["provider"] = new Dictionary<string, object?>
                        {
                            ["@id"] = localBusiness["@id"]
                        },
                        ["areaServed"] = localBusiness["areaServed"],
                        ["serviceType"] = "Transport materiałów i maszyn"
                    };


                    return new Dictionary<string, object?>
                    {
                        ["@type"] = "ListItem",
                        ["position"] = index + 1,
                        ["item"] = transportServiceItem
                    };
                }).ToArray()
        };

        var schemaGraph = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = new object[] { breadcrumbSchema, transportListSchema, localBusiness }
        };

        SchemaJson = JsonSerializer.Serialize(schemaGraph, new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        });
    }
}
