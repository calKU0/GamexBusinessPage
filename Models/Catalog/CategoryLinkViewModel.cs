using GamexBusinessPage.Services.Seo;

namespace GamexBusinessPage.Models.Catalog;

public sealed class CategoryLinkViewModel
{
    public CategoryLinkViewModel(IReadOnlyList<CategoryLinkItem> links)
    {
        Links = links;
    }

    public IReadOnlyList<CategoryLinkItem> Links { get; }
}

public sealed class CategoryLinkItem
{
    public CategoryLinkItem(string label, string url, bool isActive = false, string? anchorId = null)
    {
        Label = label;
        Url = url;
        IsActive = isActive;
        AnchorId = anchorId;
    }

    public string Label { get; }

    public string Url { get; }

    public bool IsActive { get; }

    /// <summary>
    /// Id of the section this link belongs to on the unfiltered listing. Lets
    /// the scroll spy pair a link with its section exactly, instead of matching
    /// the two by their visible text.
    /// </summary>
    public string? AnchorId { get; }
}

/// <summary>
/// The categories of a listing: the links in its sidebar and the one selected by
/// the address.
/// </summary>
/// <remarks>
/// Each category keeps its own URL rather than being an anchor on one long page.
/// They carry their own title, description and canonical, which is what makes
/// them rank for phrases like "wynajem minikoparki"; folding them into a single
/// page would give that up. The switch between them is smoothed on the client
/// instead - see the catalog navigation in site.js.
/// </remarks>
public static class CategoryFilterLinks
{
    /// <summary>Anchor for the top of a listing, used by the "all items" view.</summary>
    public const string AllAnchorId = "katalog";

    /// <summary>
    /// Section id for a category. Uses the machine slugifier so the ids stay
    /// valid HTML and match the anchors referenced by the structured data.
    /// </summary>
    public static string AnchorFor(string key) => MachineCatalog.BuildSlug(key);

    public static IReadOnlyList<CategoryLinkItem> Build(
        string listPath,
        string allLabel,
        IEnumerable<(string Key, string DisplayName)> categories,
        string? selectedKey)
    {
        var links = new List<CategoryLinkItem>
        {
            new(allLabel, listPath, string.IsNullOrWhiteSpace(selectedKey), AllAnchorId)
        };

        foreach (var (key, displayName) in categories)
        {
            links.Add(new CategoryLinkItem(
                displayName,
                OfferUrls.Category(listPath, key),
                string.Equals(selectedKey, key, StringComparison.OrdinalIgnoreCase),
                AnchorFor(key)));
        }

        return links;
    }

    /// <summary>
    /// The key of the category in the address, or null on the full listing.
    /// </summary>
    /// <remarks>
    /// The value is then taken out of the route: links to the same page would
    /// otherwise inherit it, and "all machines" in the menu would lead back to the
    /// category being viewed.
    /// </remarks>
    public static string? TakeSelected(HttpRequest request, IEnumerable<string> keys)
    {
        return request.RouteValues.Remove("category", out var slug)
            ? keys.FirstOrDefault(key => string.Equals(AnchorFor(key), slug?.ToString(), StringComparison.OrdinalIgnoreCase))
            : null;
    }

    /// <summary>
    /// Where an address from before the categories had paths of their own
    /// ("?category=Koparki") lives now, or null when the request is not one.
    /// Google has many of them indexed.
    /// </summary>
    public static string? MovedTo(HttpRequest request, string listPath, IEnumerable<string> keys)
    {
        if (!request.Query.TryGetValue("category", out var value))
        {
            return null;
        }

        var key = keys.FirstOrDefault(key => string.Equals(key, value.ToString().Trim(), StringComparison.OrdinalIgnoreCase));
        return key is null ? listPath : OfferUrls.Category(listPath, key);
    }
}
