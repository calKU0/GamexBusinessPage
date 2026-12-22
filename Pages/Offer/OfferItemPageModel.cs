using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Models.Contact;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GamexBusinessPage.Pages.Offer;

/// <summary>
/// The page of one service or one means of transport; both use _OfferItem.cshtml.
/// </summary>
/// <remarks>
/// Not in the output cache: the page holds the contact form, and a cached copy
/// would give every visitor the same antiforgery token.
/// </remarks>
public abstract class OfferItemPageModel : PageModel
{
    public OfferItem Item { get; private set; } = null!;

    /// <summary>The listing the item belongs to, e.g. "Usługi" at /oferta/uslugi.</summary>
    public string ListName { get; private set; } = string.Empty;

    public string ListPath { get; private set; } = string.Empty;

    public string CategoryPath => OfferUrls.Category(ListPath, Item.CategoryKey ?? string.Empty);

    /// <summary>The text before the first heading, or the card description when there is none.</summary>
    public PageTextSection Lead { get; private set; } = new(null, []);

    public IReadOnlyList<PageTextSection> Sections { get; private set; } = [];

    public IReadOnlyList<(string Name, string Value)> Facts { get; private set; } = [];

    /// <summary>The rest of the listing, the item's own category first.</summary>
    public IReadOnlyList<OfferItem> OtherItems { get; private set; } = [];

    public ContactFormViewModel ContactForm { get; private set; } = new([], null, false);

    public string? SchemaJson { get; private set; }

    [TempData]
    public string? ContactFormStatusMessage { get; set; }

    [TempData]
    public bool? ContactFormStatusSuccess { get; set; }

    protected IActionResult Show(
        string slug,
        IReadOnlyList<OfferItem> items,
        string listName,
        string listPath,
        Func<OfferItem, string?>? weightLimit = null)
    {
        var item = items.FirstOrDefault(item => string.Equals(item.Slug, slug, StringComparison.OrdinalIgnoreCase));
        if (item is null)
        {
            return NotFound();
        }

        Item = item;
        ListName = listName;
        ListPath = listPath;

        var sections = PageText.Parse(item.PageText);
        var hasLead = sections.Count > 0 && sections[0].Heading is null;
        Lead = hasLead
            ? sections[0]
            : new PageTextSection(null, string.IsNullOrWhiteSpace(item.Description) ? [] : [new PageTextBlock(false, [item.Description])]);
        Sections = hasLead ? sections.Skip(1).ToList() : sections;

        Facts = new (string Name, string? Value)[]
            {
                ("Ładowność", weightLimit?.Invoke(item)),
                ("Sprzęt i operatorzy", "własne"),
                ("Wycena", "bezpłatna"),
                ("Obszar działania", "Małopolska, Śląsk, Świętokrzyskie")
            }
            .Where(fact => !string.IsNullOrWhiteSpace(fact.Value))
            .Select(fact => (fact.Name, fact.Value!))
            .ToList();

        OtherItems = items
            .Where(other => other != item)
            .OrderBy(other => other.CategoryKey == item.CategoryKey ? 0 : 1)
            .ToList();

        ContactForm = new ContactFormViewModel(
            [], null, false,
            new ContactFormInputModel { Subject = item.DisplayName.Length <= 150 ? item.DisplayName : null },
            ContactFormStatusMessage, ContactFormStatusSuccess);

        var path = $"{listPath}/{item.Slug}";
        var url = SiteUrls.BaseUrl + path;
        var description = string.IsNullOrWhiteSpace(item.MetaDescription)
            ? $"{item.DisplayName} – GAMEX Olkusz. {item.Description} Wycena bezpłatna."
            : item.MetaDescription;

        ViewData["Title"] = item.Heading + (item.Heading.Contains("Olkusz", StringComparison.OrdinalIgnoreCase) ? " | GAMEX" : " | GAMEX Olkusz");
        ViewData["Description"] = description;
        ViewData["Keywords"] = $"{item.DisplayName.ToLowerInvariant()}, {item.CategoryDisplayName?.ToLowerInvariant()}, GAMEX Olkusz, Małopolska, Śląsk, Świętokrzyskie";
        ViewData["CanonicalUrl"] = url;
        ViewData["MarkdownUrl"] = SiteMarkdown.MarkdownUrlFor(path);
        if (!string.IsNullOrWhiteSpace(item.MainImagePath))
        {
            ViewData["OgImage"] = SiteUrls.BaseUrl + item.MainImagePath;
        }

        var localBusiness = SchemaFactory.GetLocalBusinessSchema(SiteUrls.BaseUrl);
        SchemaJson = SchemaBuilder.Serialize(new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@graph"] = new object[]
            {
                SchemaBuilder.BuildBreadcrumb(
                    ("Strona główna", $"{SiteUrls.BaseUrl}/"),
                    ("Oferta", $"{SiteUrls.BaseUrl}/oferta"),
                    (listName, SiteUrls.BaseUrl + listPath),
                    (item.CategoryDisplayName ?? string.Empty, SiteUrls.BaseUrl + CategoryPath),
                    (item.DisplayName, url)),
                SchemaFactory.BuildOfferService(item, url, description, localBusiness),
                localBusiness
            }
        });

        return Page();
    }
}
