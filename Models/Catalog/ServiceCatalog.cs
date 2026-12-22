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

public sealed class ServiceItem : OfferItem
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonIgnore]
    public override string DisplayName => Name ?? string.Empty;
}
