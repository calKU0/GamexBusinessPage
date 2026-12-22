using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Models.Contact;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;

namespace GamexBusinessPage.Pages.MachineRental;

[OutputCache(Duration = 3600, VaryByRouteValueNames = new[] { "slug" }, Tags = new[] { CatalogCache.PageTag })]
public class DetailsModel : PageModel
{
    private readonly CatalogCache _catalogCache;

    public DetailsModel(CatalogCache catalogCache)
    {
        _catalogCache = catalogCache;
    }

    public MachineItem? Machine { get; private set; }

    public ContactFormViewModel ContactForm { get; private set; } = new(Array.Empty<MachineItem>(), null, true);

    [TempData]
    public string? ContactFormStatusMessage { get; set; }

    [TempData]
    public bool? ContactFormStatusSuccess { get; set; }

    /// <summary>Machines of the same category first, then of the nearest ones on the listing.</summary>
    public IReadOnlyList<MachineItem> RelatedMachines { get; private set; } = [];

    /// <summary>Services and transport whose own text links to this machine or its category.</summary>
    public IReadOnlyList<(string Name, string Url)> RelatedOffer { get; private set; } = [];

    public string? SchemaJson { get; private set; }

    public IActionResult OnGet(string slug)
    {
        var catalog = _catalogCache.GetMachineCatalog();
        Machine = catalog.FindBySlug(slug);

        if (Machine is null)
        {
            return NotFound();
        }

        var machines = catalog.Machines
            .OrderBy(machine => machine.CategoryDisplayName)
            .ThenBy(machine => machine.DisplayName)
            .ToList();

        ContactForm = new ContactFormViewModel(machines, Machine.Slug, true, null, ContactFormStatusMessage, ContactFormStatusSuccess);

        RelatedMachines = FindRelatedMachines(catalog, Machine);
        RelatedOffer = FindRelatedOffer(Machine);

        ViewData["Title"] = BuildTitle(Machine);
        ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor($"{SiteMarkdown.MachinesPath}/{Machine.Slug}");
        // When a machine carries its own description, its first sentence becomes the
        // meta description, so every card gets unique copy rather than a variant of
        // the same template.
        // Only the lead paragraph, so a one-sentence lead does not run on into the
        // next paragraph.
        var lead = Machine.DescriptionParagraphs.FirstOrDefault();
        var firstSentence = string.IsNullOrWhiteSpace(lead)
            ? null
            : lead.Split(". ", StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()?.Trim().TrimEnd('.');

        var prefix = $"{Machine.DisplayName} na wynajem z operatorem. ";
        const string suffix = " GAMEX Olkusz.";
        const int limit = 160;

        if (!string.IsNullOrWhiteSpace(firstSentence))
        {
            // Google truncates the description around 160 characters. Cut on a word
            // boundary so the result does not end mid-word.
            var budget = limit - prefix.Length - suffix.Length;
            if (firstSentence.Length > budget && budget > 20)
            {
                var trimmed = firstSentence[..budget];
                var lastSpace = trimmed.LastIndexOf(' ');
                firstSentence = (lastSpace > 0 ? trimmed[..lastSpace] : trimmed).TrimEnd(',', ' ') + "…";
            }
        }

        ViewData["Description"] = string.IsNullOrWhiteSpace(firstSentence)
            ? $"{Machine.DisplayName} do wynajęcia z operatorem – {Machine.CategoryDisplayName}. Rozliczenie godzinowe, dowóz na budowę. GAMEX Olkusz."
            : prefix + firstSentence + "." + suffix;
        ViewData["Keywords"] = $"{Machine.Brand}, {Machine.Model}, wynajem {Machine.CategoryDisplayName}, maszyny budowlane Olkusz, Małopolska, Śląsk, Świętokrzyskie";

        var baseUrl = "https://gamex-olkusz.pl";
        if (!string.IsNullOrWhiteSpace(Machine.MainImagePath))
        {
            ViewData["OgImage"] = string.IsNullOrWhiteSpace(Machine.MainImagePath) ? $"{baseUrl}/images/machines/default-machine.webp" : $"{baseUrl}{Machine.MainImagePath}";
        }

        var localBusiness = SchemaFactory.GetLocalBusinessSchema(baseUrl);

        var detailsUrl = $"{baseUrl}/oferta/wypozyczenie-maszyn/{Machine.Slug}";

        var breadcrumbSchema = SchemaBuilder.BuildBreadcrumb(
            ("Strona główna", $"{baseUrl}/"),
            ("Oferta", $"{baseUrl}/oferta"),
            ("Wypożyczenie maszyn", baseUrl + OfferUrls.Machines),
            (Machine.CategoryDisplayName ?? string.Empty, baseUrl + OfferUrls.Category(OfferUrls.Machines, Machine.CategoryKey ?? string.Empty)),
            (Machine.DisplayName, detailsUrl));

        // Opis maszyny, jesli istnieje, jest znacznie lepszym sygnalem niz szablon.
        var machineSchema = SchemaFactory.BuildMachineRentalService(
            Machine,
            detailsUrl,
            string.IsNullOrWhiteSpace(Machine.Description)
                ? $"{Machine.DisplayName} do wynajęcia z operatorem. Rozliczenie godzinowe, dowóz na budowę własnym transportem. {Machine.RentalOptions}".Trim()
                : Machine.Description,
            localBusiness["@id"]);

        var schemaGraph = new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = new object[] { breadcrumbSchema, machineSchema, localBusiness }
        };

        SchemaJson = SchemaBuilder.Serialize(schemaGraph);

        return Page();
    }

    private static List<MachineItem> FindRelatedMachines(MachineCatalog catalog, MachineItem machine)
    {
        const int count = 3;
        var categories = catalog.Categories.Select(category => category.Key).ToList();
        var own = categories.IndexOf(machine.CategoryKey ?? string.Empty);

        return catalog.Categories
            .OrderBy(category => Math.Abs(categories.IndexOf(category.Key) - own))
            .SelectMany(category => category.Machines)
            .Where(other => other != machine)
            .Take(count)
            .ToList();
    }

    private List<(string Name, string Url)> FindRelatedOffer(MachineItem machine)
    {
        var links = new[] { OfferUrls.Machine(machine), OfferUrls.Category(OfferUrls.Machines, machine.CategoryKey ?? string.Empty) };
        bool MentionsMachine(OfferItem item) => links.Any(link => item.PageText?.Contains($"]({link})", StringComparison.Ordinal) == true);

        var services = _catalogCache.GetServiceCatalog().Categories.SelectMany(category => category.Services)
            .Where(MentionsMachine).Select(service => (service.DisplayName, OfferUrls.Service(service)));
        var transport = _catalogCache.GetTransportCatalog().Categories.SelectMany(category => category.Transports)
            .Where(MentionsMachine).Select(item => (item.DisplayName, OfferUrls.TransportItem(item)));

        return services.Concat(transport).ToList();
    }

    /// <summary>
    /// Google shows about 60 characters, so a long name does without "z operatorem".
    /// </summary>
    private static string BuildTitle(MachineItem machine)
    {
        var name = MachineCategoryPhrases.RentalName(machine);

        return name.Length <= 42 ? $"{name} z operatorem | GAMEX Olkusz" : $"{name} | GAMEX Olkusz";
    }
}
