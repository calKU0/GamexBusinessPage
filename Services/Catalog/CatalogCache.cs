using GamexBusinessPage.Models.Catalog;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Caching.Memory;
using System.Data.Common;

namespace GamexBusinessPage.Services.Catalog;

public sealed class CatalogCache
{
    /// <summary>
    /// Output-cache tag for the public pages built from the catalogs. Clearing a
    /// catalog evicts them too, so an admin change shows up straight away rather
    /// than when the cached page expires.
    /// </summary>
    public const string PageTag = "catalog";

    private const string MachineCatalogCacheKey = "MachineCatalog";
    private const string ServiceCatalogCacheKey = "ServiceCatalog";
    private const string TransportCatalogCacheKey = "TransportCatalog";
    private const string ManufacturersCacheKey = "Manufacturers";
    private static readonly TimeSpan CacheSlidingExpiration = TimeSpan.FromHours(1);
    private static readonly TimeSpan FallbackLifetime = TimeSpan.FromMinutes(2);

    private readonly IWebHostEnvironment _environment;
    private readonly IMemoryCache _cache;
    private readonly IOutputCacheStore _outputCache;
    private readonly ICatalogStore _store;
    private readonly JsonCatalogStore _jsonStore;
    private readonly ILogger<CatalogCache> _logger;

    public CatalogCache(
        IWebHostEnvironment environment,
        IMemoryCache cache,
        IOutputCacheStore outputCache,
        ICatalogStore store,
        JsonCatalogStore jsonStore,
        ILogger<CatalogCache> logger)
    {
        _store = store;
        _jsonStore = jsonStore;
        _logger = logger;
        _environment = environment;
        _cache = cache;
        _outputCache = outputCache;
    }

    public MachineCatalog GetMachineCatalog()
    {
        return GetOrCreate(MachineCatalogCacheKey, "Data/machines.json", store => MachineCatalog.Create(store.LoadMachines()));
    }

    public ServiceCatalog GetServiceCatalog()
    {
        return GetOrCreate(ServiceCatalogCacheKey, "Data/services.json", store => ServiceCatalog.Create(store.LoadServices()));
    }

    public TransportCatalog GetTransportCatalog()
    {
        return GetOrCreate(TransportCatalogCacheKey, "Data/transport.json", store => TransportCatalog.Create(store.LoadTransport()));
    }

    public IReadOnlyList<Manufacturer> GetManufacturers()
    {
        return GetOrCreate<IReadOnlyList<Manufacturer>>(ManufacturersCacheKey, "Data/" + ManufacturerList.FileName, store => store.LoadManufacturers());
    }

    public void ClearMachineCatalog()
    {
        Clear(MachineCatalogCacheKey);
    }

    public void ClearServiceCatalog()
    {
        Clear(ServiceCatalogCacheKey);
    }

    public void ClearTransportCatalog()
    {
        Clear(TransportCatalogCacheKey);
    }

    public void ClearManufacturers()
    {
        Clear(ManufacturersCacheKey);
    }

    private void Clear(string cacheKey)
    {
        _cache.Remove(cacheKey);

        // The in-memory store evicts synchronously, so waiting here costs nothing.
        _outputCache.EvictByTagAsync(PageTag, CancellationToken.None).AsTask().GetAwaiter().GetResult();
    }

    private T GetOrCreate<T>(string cacheKey, string dataFile, Func<ICatalogStore, T> load)
    {
        return _cache.GetOrCreate(cacheKey, entry =>
        {
            entry.SetSlidingExpiration(CacheSlidingExpiration);

            if (!ReferenceEquals(_store, _jsonStore))
            {
                return LoadFromDatabase(entry, load);
            }

            // Data/ is not part of the deployment: it changes on the server, through
            // the admin panel or a file uploaded over FTP. Watching the file makes
            // an FTP upload show up straight away too. With steady traffic the
            // sliding expiration alone would keep the old catalog until a restart.
            entry.AddExpirationToken(_environment.ContentRootFileProvider.Watch(dataFile));
            entry.RegisterPostEvictionCallback((_, _, reason, _) =>
            {
                if (reason == EvictionReason.TokenExpired)
                {
                    _outputCache.EvictByTagAsync(PageTag, CancellationToken.None).AsTask().GetAwaiter().GetResult();
                }
            });

            return load(_store);
        })!;
    }

    /// <summary>
    /// Every public page reads a catalog, the layout included, so a database that is
    /// down would take the whole site with it. The JSON copy keeps the offer online
    /// instead; it is held briefly so the site returns to the database by itself.
    /// </summary>
    private T LoadFromDatabase<T>(ICacheEntry entry, Func<ICatalogStore, T> load)
    {
        try
        {
            return load(_store);
        }
        catch (Exception ex) when (ex is DbException or InvalidOperationException { InnerException: DbException }
            or Microsoft.EntityFrameworkCore.Storage.RetryLimitExceededException)
        {
            _logger.LogError(ex, "Reading the catalog from the database failed. Serving the JSON copy.");
            entry.AbsoluteExpirationRelativeToNow = FallbackLifetime;
            return load(_jsonStore);
        }
    }
}
