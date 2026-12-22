using System.Text.Json.Serialization;

namespace GamexBusinessPage.Models.Catalog;

public sealed class TransportCatalog
{

    public TransportCatalog(IReadOnlyList<TransportCategory> categories)
    {
        Categories = categories;
    }

    public IReadOnlyList<TransportCategory> Categories { get; }

    /// <summary>Builds the catalog from its categories, given in display order.</summary>
    public static TransportCatalog Create(IReadOnlyDictionary<string, List<TransportItem>> data)
    {
        var categories = new List<TransportCategory>();

        foreach (var (categoryKey, items) in data)
        {
            var displayName = categoryKey;
            var transports = items ?? new List<TransportItem>();

            foreach (var transport in transports)
            {
                transport.CategoryKey = categoryKey;
                transport.CategoryDisplayName = displayName;
            }

            categories.Add(new TransportCategory(categoryKey, displayName, transports));
        }

        return new TransportCatalog(categories);
    }
}

public sealed class TransportCategory
{
    public TransportCategory(string key, string displayName, IReadOnlyList<TransportItem> transports)
    {
        Key = key;
        DisplayName = displayName;
        Transports = transports;
    }

    public string Key { get; }

    public string DisplayName { get; }

    public IReadOnlyList<TransportItem> Transports { get; }
}

public sealed class TransportItem
{
    /// <summary>Database key; 0 when the catalog is read from JSON or the item is new.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    [JsonPropertyName("vehicle")]
    public string? Vehicle { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("images")]
    public List<CatalogImage> Images { get; set; } = [];

    [JsonPropertyName("weight_limit")]
    public string? WeightLimit { get; set; }

    [JsonPropertyName("highlight")]
    public string? Highlight { get; set; }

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
