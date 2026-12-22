using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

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

        public IReadOnlyList<MachineCategory> FilteredCategories { get; private set; } = Array.Empty<MachineCategory>();

        public void OnGet(string? category)
        {
            var catalog = _catalogCache.GetMachineCatalog();
            Categories = catalog.Categories;

            var selectedCategory = string.IsNullOrWhiteSpace(category)
                ? null
                : Categories.FirstOrDefault(item => string.Equals(item.Key, category, StringComparison.OrdinalIgnoreCase));

            // Only a key that actually matched, so an unknown value falls back to
            // the full listing with the "all" link marked.
            SelectedCategoryKey = selectedCategory?.Key;
            SelectedCategoryName = selectedCategory?.DisplayName;

            FilteredCategories = selectedCategory is null
                ? Categories
                : new[] { selectedCategory };

            Machines = selectedCategory is null
                ? catalog.Machines
                : selectedCategory.Machines;

            const string listUrl = "https://gamex-olkusz.pl/oferta/wypozyczenie-maszyn";
            ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(SiteMarkdown.MachinesPath);

            if (selectedCategory is not null)
            {
                SelectedCategoryRentalPhrase = MachineCategoryPhrases.RentalPhrase(selectedCategory.Key);

                // "Wynajem koparek z operatorem – Olkusz" matches what people search
                // for ("wynajem koparki olkusz"); the old "Wynajem: Koparki" did not.
                ViewData["Title"] = SelectedCategoryRentalPhrase is null
                    ? $"Wynajem: {SelectedCategoryName} | Wypożyczalnia maszyn GAMEX Olkusz"
                    : $"Wynajem {SelectedCategoryRentalPhrase} z operatorem – Olkusz | GAMEX";
                ViewData["Description"] = SelectedCategoryRentalPhrase is null
                    ? $"{SelectedCategoryName} do wynajęcia z operatorem – GAMEX Olkusz. Dostępne maszyny: {Machines.Count}. Transport na budowę własnym sprzętem. Woj. małopolskie, śląskie i świętokrzyskie."
                    : $"Wynajem {SelectedCategoryRentalPhrase} z operatorem – GAMEX Olkusz. Dostępne maszyny: {Machines.Count}. Dowóz na budowę własnym transportem. Olkusz, Małopolska, Śląsk, Świętokrzyskie.";
                ViewData["Keywords"] = $"wynajem {SelectedCategoryName!.ToLowerInvariant()}, wypożyczalnia maszyn budowlanych, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = $"{listUrl}?category={Uri.EscapeDataString(selectedCategory.Key)}";
            }
            else
            {
                ViewData["Title"] = "Wypożyczalnia maszyn budowlanych Olkusz – koparki, walce | GAMEX";
                ViewData["Description"] = "Wynajem maszyn budowlanych z operatorem: koparki, minikoparki, walce, rozkładarki asfaltu i frezarki. Transport na budowę. Małopolska, Śląsk, Świętokrzyskie.";
                ViewData["Keywords"] = "wypożyczalnia maszyn budowlanych, wynajem koparki, wynajem minikoparki, wynajem walca, wynajem ładowarki, sprzęt budowlany, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
                ViewData["CanonicalUrl"] = listUrl;
            }

            CategoryLinks = CategoryFilterLinks.Build(
                Url,
                "/Offer/MachineRental/MachineRental",
                "Wszystkie maszyny",
                Categories.Select(item => (item.Key, item.DisplayName)),
                SelectedCategoryKey);

            var baseUrl = "https://gamex-olkusz.pl";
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
                        ["name"] = "Wypożyczenie maszyn",
                        ["item"] = $"{baseUrl}/oferta/wypozyczenie-maszyn"
                    }
                }
            };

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

            SchemaJson = JsonSerializer.Serialize(schemaGraph, new JsonSerializerOptions
            {
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
        }
    }
}
