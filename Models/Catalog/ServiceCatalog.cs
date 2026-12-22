using System.Text.Json.Serialization;

namespace GamexBusinessPage.Models.Catalog;

public sealed class ServiceCatalog
{

    public ServiceCatalog(IReadOnlyList<ServiceCategory> categories)
    {
        Categories = categories;
    }

    public IReadOnlyList<ServiceCategory> Categories { get; }

    /// <summary>Builds the catalog from its categories, given in display order.</summary>
    public static ServiceCatalog Create(IReadOnlyDictionary<string, List<ServiceItem>> data)
    {
        var categories = new List<ServiceCategory>();

        foreach (var (categoryKey, items) in data)
        {
            var displayName = categoryKey;
            var services = items ?? new List<ServiceItem>();

            foreach (var service in services)
            {
                service.CategoryKey = categoryKey;
                service.CategoryDisplayName = displayName;
            }

            categories.Add(new ServiceCategory(categoryKey, displayName, services));
        }

        return new ServiceCatalog(categories);
    }
}

public sealed class ServiceCategory
{
    public ServiceCategory(string key, string displayName, IReadOnlyList<ServiceItem> services)
    {
        Key = key;
        DisplayName = displayName;
        Services = services;
    }

    public string Key { get; }

    public string DisplayName { get; }

    public IReadOnlyList<ServiceItem> Services { get; }
}

public sealed class ServiceItem
{
    /// <summary>Database key; 0 when the catalog is read from JSON or the item is new.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("images")]
    public List<CatalogImage> Images { get; set; } = [];

    [JsonPropertyName("highlight")]
    public string? Highlight { get; set; }

    /// <summary>Anchor id on the services page. Built with the same slugifier as
    /// the machine URLs, so it copes with Polish characters and never produces
    /// ids containing spaces.</summary>
    [JsonIgnore]
    public string AnchorId => "usluga-" + MachineCatalog.BuildSlug(Name ?? string.Empty);

    [JsonIgnore]
    public string? CategoryKey { get; set; }

    [JsonIgnore]
    public string? CategoryDisplayName { get; set; }

    [JsonIgnore]
    public string? MainImagePath
    {
        get
        {
            return Images.FirstOrDefault(image => image.IsMain)?.Path
                ?? Images.FirstOrDefault()?.Path;
        }
    }
}
