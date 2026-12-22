using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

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

    public TransportCategory? Selected { get; private set; }

    /// <summary>The category's own text; null when it has none. HDS has its own section on the page.</summary>
    public CategoryText? CategoryText { get; private set; }

    public bool IsHds { get; private set; }

    /// <summary>
    /// The HDS section answers searches such as "usługi dźwigowe olkusz", so it
    /// shows on the full listing and on the HDS category, not on the others.
    /// </summary>
    public bool ShowHdsSection { get; private set; }

    public IReadOnlyList<CategoryLinkItem> CategoryLinks { get; private set; } = Array.Empty<CategoryLinkItem>();

    public string? SchemaJson { get; private set; }

    public IActionResult OnGet()
    {
        var catalog = _catalogCache.GetTransportCatalog();
        Categories = catalog.Categories;

        var keys = Categories.Select(item => item.Key).ToList();
        if (CategoryFilterLinks.MovedTo(Request, OfferUrls.Transport, keys) is { } movedTo)
        {
            return RedirectPermanent(movedTo);
        }

        var selectedKey = CategoryFilterLinks.TakeSelected(Request, keys);
        var selected = Categories.FirstOrDefault(item => item.Key == selectedKey);

        Selected = selected;
        CategoryText = CategoryText.For(selected?.Key);
        FilteredCategories = selected is null ? Categories : new[] { selected };

        const string listUrl = SiteUrls.BaseUrl + OfferUrls.Transport;
        ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(SiteMarkdown.TransportPath);

        IsHds = selected?.Key.Contains("HDS", StringComparison.OrdinalIgnoreCase) == true;
        ShowHdsSection = selected is null || IsHds;

        if (IsHds)
        {
            ViewData["Title"] = "Usługi HDS – transport z rozładunkiem żurawiem, Olkusz | GAMEX";
            ViewData["Description"] = "Transport z rozładunkiem HDS: palety, kręgi, studnie, krawężniki i stal odkładamy żurawiem tam, gdzie mają leżeć. GAMEX Olkusz – Małopolska, Śląsk, Świętokrzyskie.";
            ViewData["Keywords"] = "usługi HDS Olkusz, transport z HDS, rozładunek HDS, żuraw na samochodzie, usługi dźwigowe Olkusz, GAMEX";
            ViewData["CanonicalUrl"] = SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Transport, selected!.Key);
        }
        else if (selected is not null)
        {
            ViewData["Title"] = CategoryText?.Title ?? $"{selected.DisplayName} – transport | GAMEX Olkusz";
            ViewData["Description"] = CategoryText?.Description ?? $"{selected.DisplayName} – GAMEX Olkusz. Własny tabor, realizacja na terenie województwa małopolskiego, śląskiego i świętokrzyskiego.";
            ViewData["Keywords"] = $"{selected.DisplayName.ToLowerInvariant()}, transport, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
            ViewData["CanonicalUrl"] = SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Transport, selected.Key);
        }
        else
        {
            ViewData["Title"] = "Transport kruszyw, laweta i usługi HDS – Olkusz | GAMEX";
            ViewData["Description"] = "Transport kruszyw i ziemi, przewóz maszyn naczepą niskopodwoziową i lawetą oraz usługi HDS: rozładunek i podnoszenie żurawiem. GAMEX Olkusz, Małopolska i Śląsk.";
            ViewData["Keywords"] = "Gamex, Olkusz, transport materiałów, transport maszyn, HDS, laweta, niskopodwoziowy, wywrotka, Małopolska";
            ViewData["CanonicalUrl"] = listUrl;
        }

        CategoryLinks = CategoryFilterLinks.Build(
            OfferUrls.Transport,
            "Wszystkie opcje",
            Categories.Select(item => (item.Key, item.DisplayName)),
            selected?.Key);

        var baseUrl = "https://gamex-olkusz.pl";

        var localBusiness = SchemaFactory.GetLocalBusinessSchema(baseUrl);

        var breadcrumbs = new List<(string Name, string Url)>
        {
            ("Strona główna", $"{baseUrl}/"),
            ("Oferta", $"{baseUrl}/oferta"),
            ("Transport", listUrl)
        };
        if (selected is not null)
        {
            breadcrumbs.Add((selected.DisplayName, SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Transport, selected.Key)));
        }

        var breadcrumbSchema = SchemaBuilder.BuildBreadcrumb([.. breadcrumbs]);

        var transportListSchema = new Dictionary<string, object?>
        {
            ["@type"] = "ItemList",
            ["name"] = "Transport materiałów i maszyn Gamex Olkusz",
            ["itemListElement"] = FilteredCategories
                .SelectMany(transportCategory => transportCategory.Transports)
                .Select((transport, index) =>
                {
                    var transportServiceItem = SchemaFactory.BuildOfferService(
                        transport, baseUrl + OfferUrls.TransportItem(transport), transport.Description, localBusiness);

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

        SchemaJson = SchemaBuilder.Serialize(schemaGraph);

        return Page();
    }
}
