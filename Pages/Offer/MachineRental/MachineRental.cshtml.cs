using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace GamexBusinessPage.Pages.MachineRental
{
    [OutputCache(Duration = 3600, VaryByQueryKeys = new[] { "category" }, Tags = new[] { CatalogCache.PageTag })]
    public class MachineRentalModel : PageModel
    {
        private readonly CatalogCache _catalogCache;

        public MachineRentalModel(CatalogCache catalogCache)
        {
            _catalogCache = catalogCache;
        }

        public IReadOnlyList<MachineCategory> Categories { get; private set; } = Array.Empty<MachineCategory>();

        public IReadOnlyList<MachineItem> Machines { get; private set; } = Array.Empty<MachineItem>();

        public IReadOnlyList<CategoryLinkItem> CategoryLinks { get; private set; } = Array.Empty<CategoryLinkItem>();

        public string? SchemaJson { get; private set; }

        public string? SelectedCategoryKey { get; private set; }

        public string? SelectedCategoryName { get; private set; }

        /// <summary>The category after "wynajem", e.g. "koparek"; null if unknown.</summary>
        public string? SelectedCategoryRentalPhrase { get; private set; }

        /// <summary>The category's own text; null when it has none.</summary>
        public CategoryText? CategoryText { get; private set; }

        public IReadOnlyList<MachineCategory> FilteredCategories { get; private set; } = Array.Empty<MachineCategory>();

        public string CategoryUrl(string key) => _catalogCache.GetMachineCatalog().CategoryUrl(key);

        public IActionResult OnGet()
        {
            var catalog = _catalogCache.GetMachineCatalog();
            Categories = catalog.Categories;

            var keys = Categories.Select(item => item.Key).ToList();
            if (CategoryFilterLinks.MovedTo(Request, OfferUrls.Machines, keys) is { } movedTo)
            {
                return RedirectPermanent(movedTo);
            }

            var selectedKey = CategoryFilterLinks.TakeSelected(Request, keys);
            var selectedCategory = Categories.FirstOrDefault(item => item.Key == selectedKey);

            SelectedCategoryKey = selectedCategory?.Key;
            SelectedCategoryName = selectedCategory?.DisplayName;

            FilteredCategories = selectedCategory is null
                ? Categories
                : new[] { selectedCategory };

            Machines = selectedCategory is null
                ? catalog.Machines
                : selectedCategory.Machines;

            const string listUrl = SiteUrls.BaseUrl + OfferUrls.Machines;
            ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(SiteMarkdown.MachinesPath);

            if (selectedCategory is not null)
            {
                SelectedCategoryRentalPhrase = MachineCategoryPhrases.RentalPhrase(selectedCategory.Key);
                CategoryText = CategoryText.For(selectedCategory.Key);

                // "Wynajem koparek z operatorem – Olkusz" matches what people search
                // for ("wynajem koparki olkusz"); the old "Wynajem: Koparki" did not.
                ViewData["Title"] = SelectedCategoryRentalPhrase is null
                    ? $"Wynajem: {SelectedCategoryName} | Wypożyczalnia maszyn GAMEX Olkusz"
                    : $"Wynajem {SelectedCategoryRentalPhrase} z operatorem – Olkusz | GAMEX";
                ViewData["Description"] = CategoryText?.Description ?? (SelectedCategoryRentalPhrase is null
                    ? $"{SelectedCategoryName} do wynajęcia z operatorem – GAMEX Olkusz. Dostępne maszyny: {Machines.Count}. Transport na budowę własnym sprzętem. Woj. małopolskie, śląskie i świętokrzyskie."
                    : $"Wynajem {SelectedCategoryRentalPhrase} z operatorem – GAMEX Olkusz. Dostępne maszyny: {Machines.Count}. Dowóz na budowę własnym transportem. Olkusz, Małopolska, Śląsk, Świętokrzyskie.");
                ViewData["Keywords"] = $"wynajem {SelectedCategoryName!.ToLowerInvariant()}, wypożyczalnia maszyn budowlanych, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Machines, selectedCategory.Key);
            }
            else
            {
                ViewData["Title"] = "Wypożyczalnia maszyn budowlanych Olkusz – koparki, walce | GAMEX";
                ViewData["Description"] = "Wynajem maszyn budowlanych z operatorem: koparki, minikoparki, walce, rozkładarki asfaltu i frezarki. Transport na budowę. Małopolska, Śląsk, Świętokrzyskie.";
                ViewData["Keywords"] = "wypożyczalnia maszyn budowlanych, wynajem koparki, wynajem minikoparki, wynajem walca, wynajem ładowarki, sprzęt budowlany, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = listUrl;
            }

            CategoryLinks = CategoryFilterLinks.Build(
                OfferUrls.Machines,
                "Wszystkie maszyny",
                Categories.Select(item => (item.Key, item.DisplayName)),
                SelectedCategoryKey);

            var baseUrl = "https://gamex-olkusz.pl";
            var breadcrumbs = new List<(string Name, string Url)>
            {
                ("Strona główna", $"{baseUrl}/"),
                ("Oferta", $"{baseUrl}/oferta"),
                ("Wypożyczenie maszyn", listUrl)
            };
            if (selectedCategory is not null)
            {
                breadcrumbs.Add((selectedCategory.DisplayName, SiteUrls.BaseUrl + OfferUrls.Category(OfferUrls.Machines, selectedCategory.Key)));
            }

            var breadcrumbSchema = SchemaBuilder.BuildBreadcrumb([.. breadcrumbs]);

            var localBusiness = SchemaFactory.GetLocalBusinessSchema(baseUrl);

            var machinesListSchema = new Dictionary<string, object?>
            {
                ["@type"] = "ItemList",
                ["name"] = "Maszyny budowlane do wynajęcia",
                ["url"] = $"{baseUrl}/oferta/wypozyczenie-maszyn",
                ["numberOfItems"] = Machines.Count,
                ["itemListElement"] = Machines.Select((machine, index) =>
                {
                    var machineUrl = $"{baseUrl}{Url.RouteUrl(new { page = "/Offer/MachineRental/Details", slug = machine.Slug })}";

                    var rentalSchema = SchemaFactory.BuildMachineRentalService(
                        machine,
                        machineUrl,
                        $"{machine.DisplayName} do wynajęcia z operatorem. Rozliczenie godzinowe, dowóz na budowę własnym transportem. {machine.RentalOptions}".Trim(),
                        localBusiness["@id"]);

                    return new Dictionary<string, object?>
                    {
                        ["@type"] = "ListItem",
                        ["position"] = index + 1,
                        ["item"] = rentalSchema
                    };
                }).ToArray()
            };

            var schemaGraph = new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@graph"] = new object[] { breadcrumbSchema, machinesListSchema, localBusiness }
            };

            SchemaJson = SchemaBuilder.Serialize(schemaGraph);

            return Page();
        }
    }
}
