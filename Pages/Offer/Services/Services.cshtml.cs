using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace GamexBusinessPage.Pages.Services
{
    [OutputCache(Duration = 3600, VaryByQueryKeys = new[] { "category" }, Tags = new[] { CatalogCache.PageTag })]
    public class RoadRenovationModel : PageModel
    {
        private readonly CatalogCache _catalogCache;

        public RoadRenovationModel(CatalogCache catalogCache)
        {
            _catalogCache = catalogCache;
        }

        public IReadOnlyList<ServiceCategory> Categories { get; private set; } = Array.Empty<ServiceCategory>();

        public IReadOnlyList<ServiceCategory> FilteredCategories { get; private set; } = Array.Empty<ServiceCategory>();

        public ServiceCategory? Selected { get; private set; }

        public IReadOnlyList<CategoryLinkItem> CategoryLinks { get; private set; } = Array.Empty<CategoryLinkItem>();

        public string? SchemaJson { get; private set; }

        public IActionResult OnGet()
        {
            var catalog = _catalogCache.GetServiceCatalog();
            Categories = catalog.Categories;

            var keys = Categories.Select(item => item.Key).ToList();
            if (CategoryFilterLinks.MovedTo(Request, OfferUrls.Services, keys) is { } movedTo)
            {
                return RedirectPermanent(movedTo);
            }

            var selectedKey = CategoryFilterLinks.TakeSelected(Request, keys);
            var selected = Categories.FirstOrDefault(item => item.Key == selectedKey);

            Selected = selected;
            FilteredCategories = selected is null ? Categories : new[] { selected };

            const string listUrl = SiteUrls.BaseUrl + OfferUrls.Services;
            ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(SiteMarkdown.ServicesPath);

            if (selected is not null)
            {
                ViewData["Title"] = $"{selected.DisplayName} – usługi budowlane i drogowe | GAMEX Olkusz";
                ViewData["Description"] = $"{selected.DisplayName} – GAMEX Olkusz. Realizacje na terenie Małopolski, Śląska i Świętokrzyskiego. Własne maszyny i operatorzy, wycena w jeden dzień roboczy.";
                ViewData["Keywords"] = $"{selected.DisplayName.ToLowerInvariant()}, usługi drogowe, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Services, selected.Key);
            }
            else
            {
                ViewData["Title"] = "Budowa dróg, chodników i placów – usługi drogowe | GAMEX Olkusz";
                ViewData["Description"] = "Budowa i remonty dróg, chodników, parkingów i placów. Roboty ziemne, podbudowy, nawierzchnie asfaltowe i kostka brukowa. GAMEX Olkusz – Małopolska, Śląsk, Świętokrzyskie.";
                ViewData["Keywords"] = "Gamex, Olkusz, remonty dróg, usługi drogowe, nawierzchnie asfaltowe, usługi budowlane, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = listUrl;
            }

            CategoryLinks = CategoryFilterLinks.Build(
                OfferUrls.Services,
                "Wszystkie usługi",
                Categories.Select(item => (item.Key, item.DisplayName)),
                selected?.Key);

            var baseUrl = "https://gamex-olkusz.pl";

            var localBusiness = SchemaFactory.GetLocalBusinessSchema(baseUrl);

            var breadcrumbs = new List<(string Name, string Url)>
            {
                ("Strona główna", $"{baseUrl}/"),
                ("Oferta", $"{baseUrl}/oferta"),
                ("Usługi", listUrl)
            };
            if (selected is not null)
            {
                breadcrumbs.Add((selected.DisplayName, SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Services, selected.Key)));
            }

            var breadcrumbSchema = SchemaBuilder.BuildBreadcrumb([.. breadcrumbs]);

            var services = FilteredCategories
                .SelectMany(serviceCategory => serviceCategory.Services)
                .ToList();

            var servicesListSchema = new Dictionary<string, object?>
            {
                ["@type"] = "ItemList",
                ["name"] = "Usługi drogowe Gamex",
                ["url"] = $"{baseUrl}/oferta/uslugi",
                ["numberOfItems"] = services.Count,
                ["itemListOrder"] = "https://schema.org/ItemListOrderAscending",
                ["itemListElement"] = services
                    .Select((service, index) =>
                    {
                        var serviceItem = SchemaFactory.BuildOfferService(
                            service, baseUrl + OfferUrls.Service(service), service.Description, localBusiness);

                        return new Dictionary<string, object?>
                        {
                            ["@type"] = "ListItem",
                            ["position"] = index + 1,
                            ["item"] = serviceItem
                        };
                    }).ToArray()
            };

            var schemaGraph = new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@graph"] = new object[] { breadcrumbSchema, servicesListSchema, localBusiness }
            };

            SchemaJson = SchemaBuilder.Serialize(schemaGraph);

            return Page();
        }
    }
}
