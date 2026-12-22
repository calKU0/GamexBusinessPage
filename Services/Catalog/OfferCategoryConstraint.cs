using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Services.Catalog;

/// <summary>
/// Lets a listing answer for the addresses of its categories only, for example
/// "{category:offerCategory(services)?}". Any other name at that level belongs to
/// the page of a single machine, service or means of transport.
/// </summary>
public sealed class OfferCategoryConstraint : IRouteConstraint
{
    private readonly string _catalog;

    public OfferCategoryConstraint(string catalog)
    {
        _catalog = catalog;
    }

    public bool Match(HttpContext? httpContext, IRouter? route, string routeKey, RouteValueDictionary values, RouteDirection routeDirection)
    {
        if (routeDirection == RouteDirection.UrlGeneration || httpContext is null)
        {
            return true;
        }

        var slug = values[routeKey]?.ToString();
        return Keys(httpContext.RequestServices.GetRequiredService<CatalogCache>())
            .Any(key => string.Equals(MachineCatalog.BuildSlug(key), slug, StringComparison.OrdinalIgnoreCase));
    }

    private IEnumerable<string> Keys(CatalogCache cache) => _catalog switch
    {
        "machines" => cache.GetMachineCatalog().Categories.Select(category => category.Key),
        "services" => cache.GetServiceCatalog().Categories.Select(category => category.Key),
        "transport" => cache.GetTransportCatalog().Categories.Select(category => category.Key),
        _ => throw new InvalidOperationException($"Unknown catalog: {_catalog}")
    };
}
