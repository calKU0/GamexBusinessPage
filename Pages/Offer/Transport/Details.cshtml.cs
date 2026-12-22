using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Pages.Offer;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;

namespace GamexBusinessPage.Pages.Transport;

public class TransportDetailsModel : OfferItemPageModel
{
    private readonly CatalogCache _catalogCache;

    public TransportDetailsModel(CatalogCache catalogCache)
    {
        _catalogCache = catalogCache;
    }

    public IActionResult OnGet(string slug) => Show(
        slug,
        _catalogCache.GetTransportCatalog().Categories.SelectMany(category => category.Transports).ToList(),
        "Transport",
        OfferUrls.Transport,
        item => ((TransportItem)item).WeightLimit);
}
