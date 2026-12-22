using GamexBusinessPage.Pages.Offer;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;

namespace GamexBusinessPage.Pages.Services;

public class ServiceDetailsModel : OfferItemPageModel
{
    private readonly CatalogCache _catalogCache;

    public ServiceDetailsModel(CatalogCache catalogCache)
    {
        _catalogCache = catalogCache;
    }

    public IActionResult OnGet(string slug) => Show(
        slug,
        _catalogCache.GetServiceCatalog().Categories.SelectMany(category => category.Services).ToList(),
        "Usługi",
        OfferUrls.Services);
}
