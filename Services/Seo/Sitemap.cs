using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Catalog;
using System.Security;
using System.Text;

namespace GamexBusinessPage.Services.Seo;

/// <summary>
/// /sitemap.xml: every page meant for Google, each at its canonical address.
/// </summary>
/// <remarks>
/// Addresses only. There is no reliable date of the last change - it used to say
/// "today" for every page, which teaches Google to ignore it - and Google does not
/// read changefreq or priority. /realizacje is left out while it is "noindex".
/// </remarks>
public static class Sitemap
{
    public static string Build(CatalogCache catalogCache, bool hasBookings)
    {
        var machines = catalogCache.GetMachineCatalog().Categories;
        var services = catalogCache.GetServiceCatalog().Categories;
        var transport = catalogCache.GetTransportCatalog().Categories;

        List<string> paths =
        [
            "/",
            "/oferta",
            OfferUrls.Machines,
            .. machines.Where(category => category.Machines.Count > 0).Select(category => OfferUrls.Category(OfferUrls.Machines, category.Key)),
            .. machines.SelectMany(category => category.Machines).Select(OfferUrls.Machine),
            OfferUrls.Services,
            .. services.Where(category => category.Services.Count > 0).Select(category => OfferUrls.Category(OfferUrls.Services, category.Key)),
            .. services.SelectMany(category => category.Services).Select(OfferUrls.Service),
            OfferUrls.Transport,
            .. transport.Where(category => category.Transports.Count > 0).Select(category => OfferUrls.Category(OfferUrls.Transport, category.Key)),
            .. transport.SelectMany(category => category.Transports).Select(OfferUrls.TransportItem),
            "/kontakt",
            "/dotacja"
        ];

        if (hasBookings)
        {
            paths.Add("/rezerwacje");
        }

        var xml = new StringBuilder();
        xml.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        xml.AppendLine("<urlset xmlns=\"http://www.sitemaps.org/schemas/sitemap/0.9\">");
        foreach (var path in paths.Distinct())
        {
            xml.AppendLine($"  <url><loc>{SecurityElement.Escape(SiteUrls.BaseUrl + path)}</loc></url>");
        }
        xml.AppendLine("</urlset>");

        return xml.ToString();
    }
}
