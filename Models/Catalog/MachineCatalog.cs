using GamexBusinessPage.Services.Seo;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

namespace GamexBusinessPage.Models.Catalog;

public sealed class MachineCatalog
{

    public MachineCatalog(IReadOnlyList<MachineCategory> categories, IReadOnlyList<MachineItem> machines)
    {
        Categories = categories;
        Machines = machines;
    }

    public IReadOnlyList<MachineCategory> Categories { get; }

    public IReadOnlyList<MachineItem> Machines { get; }

    public MachineItem? FindBySlug(string slug)
    {
        return Machines.FirstOrDefault(machine => string.Equals(machine.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Address of a category, or of the whole list when the panel no longer has it:
    /// some links on the site name a category in the page itself.
    /// </summary>
    public string CategoryUrl(string key) =>
        Categories.Any(category => string.Equals(category.Key, key, StringComparison.OrdinalIgnoreCase))
            ? OfferUrls.Category(OfferUrls.Machines, key)
            : OfferUrls.Machines;

    /// <summary>Builds the catalog from its categories, given in display order.</summary>
    public static MachineCatalog Create(IReadOnlyDictionary<string, List<MachineItem>> data)
    {
        var categories = new List<MachineCategory>();
        var machines = new List<MachineItem>();

        foreach (var (categoryKey, categoryMachines) in data)
        {
            var displayName = categoryKey;
            var items = categoryMachines ?? new List<MachineItem>();

            foreach (var machine in items)
            {
                machine.CategoryKey = categoryKey;
                machine.CategoryDisplayName = displayName;
            }

            categories.Add(new MachineCategory(categoryKey, displayName, items));
            machines.AddRange(items);
        }

        return new MachineCatalog(categories, machines);
    }

    public static string BuildSlug(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        // Unlike the other Polish letters, this one has no separate mark for the loop below to drop.
        var normalized = value.ToLowerInvariant().Replace('\u0142', 'l').Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);

        foreach (var ch in normalized)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (unicodeCategory == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                continue;
            }

            if (char.IsWhiteSpace(ch) || ch == '-' || ch == '_')
            {
                builder.Append('-');
            }
        }

        var slug = builder.ToString();
        while (slug.Contains("--", StringComparison.Ordinal))
        {
            slug = slug.Replace("--", "-", StringComparison.Ordinal);
        }

        return slug.Trim('-');
    }

    public static string GetSpecificationDisplayName(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        return key;
    }
}

public sealed class MachineCategory
{
    public MachineCategory(string key, string displayName, IReadOnlyList<MachineItem> machines)
    {
        Key = key;
        DisplayName = displayName;
        Machines = machines;
    }

    public string Key { get; }

    public string DisplayName { get; }

    public IReadOnlyList<MachineItem> Machines { get; }
}

public sealed class MachineItem
{
    /// <summary>Database key; 0 when the catalog is read from JSON or the item is new.</summary>
    [JsonIgnore]
    public int Id { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("brand")]
    public string? Brand { get; set; }

    [JsonPropertyName("images")]
    public List<CatalogImage> Images { get; set; } = [];


    [JsonPropertyName("production_year")]
    public int? ProductionYear { get; set; }

    [JsonPropertyName("weight")]
    public string? Weight { get; set; }

    [JsonPropertyName("equipment")]
    public List<string> Equipment { get; set; } = [];

    /// <summary>Opis zastosowan maszyny. Unikalna tresc na karcie - kluczowa dla SEO,
    /// bo sama tabela parametrow to dla wyszukiwarki strona o ubogiej tresci.</summary>
    [JsonPropertyName("description")]
    public string? Description { get; set; }

    /// <summary>
    /// The description split on blank lines. The first paragraph is the lead
    /// under the heading, the rest make up the "O maszynie" section.
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<string> DescriptionParagraphs =>
        string.IsNullOrWhiteSpace(Description)
            ? Array.Empty<string>()
            : Description
                .Replace("\r\n", "\n")
                .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(paragraph => paragraph.Replace('\n', ' '))
                .ToList();

    [JsonPropertyName("rental_options")]
    public string? RentalOptions { get; set; }

    [JsonPropertyName("specifications")]
    public Dictionary<string, string> Specifications { get; set; } = [];

    [JsonPropertyName("notes")]
    public string? Notes { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }

    [JsonIgnore]
    public string? CategoryKey { get; set; }

    [JsonIgnore]
    public string? CategoryDisplayName { get; set; }

    [JsonIgnore]
    public string DisplayName
    {
        get
        {
            var nameParts = new List<string>();

            if (!string.IsNullOrWhiteSpace(Brand))
            {
                nameParts.Add(Brand);
            }

            if (!string.IsNullOrWhiteSpace(Model))
            {
                nameParts.Add(Model);
            }

            if (string.IsNullOrWhiteSpace(Model) && !string.IsNullOrWhiteSpace(Type))
            {
                nameParts.Add(Type);
            }

            var displayName = string.Join(" ", nameParts);

            if (string.IsNullOrWhiteSpace(displayName) && !string.IsNullOrWhiteSpace(Type))
            {
                return Type;
            }

            return displayName;
        }
    }

    [JsonIgnore]
    public string? MainImagePath
    {
        get
        {
            return Images.FirstOrDefault(image => image.IsMain)?.Path
                ?? Images.FirstOrDefault()?.Path;
        }
    }

    [JsonIgnore]
    public IReadOnlyList<CatalogImage> OrderedImages
    {
        get
        {
            return Images
                .Where(image => !string.IsNullOrWhiteSpace(image.Path))
                .OrderByDescending(image => image.IsMain)
                .ToList();
        }
    }

    [JsonIgnore]
    public string Slug
    {
        get
        {
            var slugParts = new List<string>();

            if (!string.IsNullOrWhiteSpace(Brand))
            {
                slugParts.Add(Brand);
            }

            if (!string.IsNullOrWhiteSpace(Model))
            {
                slugParts.Add(Model);
            }

            if (string.IsNullOrWhiteSpace(Model) && !string.IsNullOrWhiteSpace(Type))
            {
                slugParts.Add(Type);
            }

            var slugSource = string.Join(" ", slugParts);

            if (string.IsNullOrWhiteSpace(slugSource) && !string.IsNullOrWhiteSpace(Type))
            {
                slugSource = Type;
            }

            return MachineCatalog.BuildSlug(slugSource);
        }
    }
}
