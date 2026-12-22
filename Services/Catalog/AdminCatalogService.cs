using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Services.Catalog;

public sealed class AdminCatalogService
{
    private readonly ICatalogStore _store;
    private readonly JsonCatalogStore _jsonStore;
    private readonly CatalogCache _catalogCache;
    private readonly ILogger<AdminCatalogService> _logger;

    public AdminCatalogService(
        ICatalogStore store,
        JsonCatalogStore jsonStore,
        CatalogCache catalogCache,
        ILogger<AdminCatalogService> logger)
    {
        _store = store;
        _jsonStore = jsonStore;
        _catalogCache = catalogCache;
        _logger = logger;
    }

    public Dictionary<string, List<MachineItem>> LoadMachineData() => _store.LoadMachines();

    public Dictionary<string, List<ServiceItem>> LoadServiceData() => _store.LoadServices();

    public Dictionary<string, List<TransportItem>> LoadTransportData() => _store.LoadTransport();

    /// <summary>The home page manufacturer strip, in display order.</summary>
    public List<Manufacturer> LoadManufacturers() => _store.LoadManufacturers();

    public void SaveMachineData(Dictionary<string, List<MachineItem>> data)
    {
        Save(store => store.SaveMachines(data));
        _catalogCache.ClearMachineCatalog();
    }

    public void SaveServiceData(Dictionary<string, List<ServiceItem>> data)
    {
        Save(store => store.SaveServices(data));
        _catalogCache.ClearServiceCatalog();
    }

    public void SaveTransportData(Dictionary<string, List<TransportItem>> data)
    {
        Save(store => store.SaveTransport(data));
        _catalogCache.ClearTransportCatalog();
    }

    public void SaveManufacturers(List<Manufacturer> manufacturers)
    {
        Save(store => store.SaveManufacturers(manufacturers));
        _catalogCache.ClearManufacturers();
    }

    /// <summary>
    /// Saves to the current store and, when that is the database, refreshes the
    /// JSON copy the public pages fall back to while the database is unreachable.
    /// </summary>
    private void Save(Action<ICatalogStore> save)
    {
        save(_store);

        if (ReferenceEquals(_store, _jsonStore))
        {
            return;
        }

        try
        {
            save(_jsonStore);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The change itself is safe in the database.
            _logger.LogWarning(ex, "The catalog was saved, but its JSON copy in Data/ could not be updated.");
        }
    }

    /// <summary>
    /// Why an item cannot be saved under this name, or null when it can. The names of
    /// items and categories make the addresses of their pages, and within a catalog
    /// those sit side by side, so every one of them has to be different.
    /// </summary>
    /// <param name="data">The catalog without the item being saved.</param>
    public static string? DescribeAddressConflict<TItem>(
        Dictionary<string, List<TItem>> data, string categoryKey, string slug, Func<TItem, string> slugOf)
    {
        var categorySlug = MachineCatalog.BuildSlug(categoryKey);
        if (slug.Length == 0 || categorySlug.Length == 0)
        {
            return "Nazwa i kategoria muszą zawierać litery lub cyfry, bo powstaje z nich adres strony.";
        }

        if (data.FirstOrDefault(pair => pair.Value.Any(item => slugOf(item) == slug)).Key is { } sameName)
        {
            return $"Pozycja o tej nazwie już istnieje w kategorii „{sameName}”.";
        }

        // A category that only differs in spelling, such as "Koparko-ładowarki".
        if (data.Keys.FirstOrDefault(key => !string.Equals(key, categoryKey, StringComparison.OrdinalIgnoreCase)
                && MachineCatalog.BuildSlug(key) == categorySlug) is { } sameCategory)
        {
            return $"Kategoria „{sameCategory}” ma już taki adres strony. Wybierz ją z listy albo podaj inną nazwę.";
        }

        return slug == categorySlug
            || data.Keys.Any(key => MachineCatalog.BuildSlug(key) == slug)
            || data.Values.Any(items => items.Any(item => slugOf(item) == categorySlug))
                ? "Pozycja i kategoria nie mogą mieć takiej samej nazwy, bo miałyby ten sam adres strony."
                : null;
    }

    public bool ReorderMachines(IReadOnlyList<CategoryOrder> order, out string? error)
    {
        var reordered = ApplyOrder(LoadMachineData(), order, out error);
        if (reordered is null)
        {
            return false;
        }

        SaveMachineData(reordered);
        return true;
    }

    public bool ReorderServices(IReadOnlyList<CategoryOrder> order, out string? error)
    {
        var reordered = ApplyOrder(LoadServiceData(), order, out error);
        if (reordered is null)
        {
            return false;
        }

        SaveServiceData(reordered);
        return true;
    }

    public bool ReorderTransport(IReadOnlyList<CategoryOrder> order, out string? error)
    {
        var reordered = ApplyOrder(LoadTransportData(), order, out error);
        if (reordered is null)
        {
            return false;
        }

        SaveTransportData(reordered);
        return true;
    }

    /// <summary>
    /// Rebuilds a catalog in the requested order. Returns null, with a reason,
    /// when the request does not describe exactly the data stored.
    /// </summary>
    /// <remarks>
    /// The public pages list categories and items in file order, so this is the
    /// whole of "ordering": the dictionary is rebuilt with its keys inserted in
    /// the new sequence and each list rearranged. Items are addressed by their
    /// position when the page was loaded rather than by name, since names are not
    /// guaranteed unique within a category.
    ///
    /// The request must be a complete permutation of what is stored. If anything
    /// was added, removed or renamed since the page was opened, saving the order
    /// would silently drop or duplicate entries - so it is refused instead.
    /// </remarks>
    public static Dictionary<string, List<TItem>>? ApplyOrder<TItem>(
        Dictionary<string, List<TItem>> current,
        IReadOnlyList<CategoryOrder> order,
        out string? error)
    {
        const string stale = "Dane zmieniły się od otwarcia tej strony. Odśwież ją i ustaw kolejność ponownie.";

        if (order.Count != current.Count)
        {
            error = stale;
            return null;
        }

        var result = new Dictionary<string, List<TItem>>(StringComparer.OrdinalIgnoreCase);

        foreach (var category in order)
        {
            if (string.IsNullOrWhiteSpace(category.Key)
                || result.ContainsKey(category.Key)
                || !current.TryGetValue(category.Key, out var items))
            {
                error = stale;
                return null;
            }

            var positions = category.Items ?? Array.Empty<int>();
            if (positions.Length != items.Count
                || positions.Any(position => position < 0 || position >= items.Count)
                || positions.Distinct().Count() != positions.Length)
            {
                error = stale;
                return null;
            }

            // Keep the key exactly as stored, whatever casing the request used.
            var storedKey = current.Keys.First(key => string.Equals(key, category.Key, StringComparison.OrdinalIgnoreCase));
            result.Add(storedKey, positions.Select(position => items[position]).ToList());
        }

        error = null;
        return result;
    }

}

/// <summary>
/// One category in a requested ordering: its key, and the positions its items
/// held when the page was loaded, listed in their new sequence.
/// </summary>
public sealed record CategoryOrder(string Key, int[] Items);
