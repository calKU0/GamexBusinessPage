using System.Text.Json.Serialization;

namespace GamexBusinessPage.Models.Catalog;

/// <summary>What a service and a means of transport have in common: a card on the
/// listing and a page of its own.</summary>
public abstract class OfferItem
{
    /// <summary>Database key; 0 when the catalog is read from JSON or the item is new.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    /// <summary>The name on the card. The address of the page is built from it.</summary>
    [JsonIgnore]
    public abstract string DisplayName { get; }

    /// <summary>One or two sentences for the card on the listing.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("images")]
    public List<CatalogImage> Images { get; set; } = [];

    [JsonPropertyName("highlight")]
    public string? Highlight { get; set; }

    /// <summary>H1 and title of the item's own page; the name when empty.</summary>
    [JsonPropertyName("page_heading")]
    public string? PageHeading { get; set; }

    /// <summary>Text of the item's own page, in the notation of <see cref="PageText"/>.</summary>
    [JsonPropertyName("page_text")]
    public string? PageText { get; set; }

    [JsonPropertyName("meta_description")]
    public string? MetaDescription { get; set; }

    [JsonIgnore]
    public string? CategoryKey { get; set; }

    [JsonIgnore]
    public string? CategoryDisplayName { get; set; }

    /// <summary>
    /// The names as one sentence: "Niwelacja terenu, korytowanie, nasypy". A name that
    /// starts with an acronym keeps its capitals.
    /// </summary>
    public static string JoinNames(IEnumerable<string> names) =>
        string.Join(", ", names.Select((name, index) =>
            index == 0 || name.Length < 2 || char.IsUpper(name[1]) ? name : char.ToLower(name[0]) + name[1..]));

    [JsonIgnore]
    public string Slug => MachineCatalog.BuildSlug(DisplayName);

    [JsonIgnore]
    public string Heading => string.IsNullOrWhiteSpace(PageHeading) ? DisplayName : PageHeading;

    [JsonIgnore]
    public string? MainImagePath =>
        Images.FirstOrDefault(image => image.IsMain)?.Path
        ?? Images.FirstOrDefault()?.Path;
}
