using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Services.Seo;

/// <summary>
/// Paths of the offer. A category and an item share one level,
/// /oferta/uslugi/roboty-ziemne and /oferta/uslugi/niwelacja-terenu;
/// <see cref="Catalog.OfferCategoryConstraint"/> tells them apart.
/// </summary>
public static class OfferUrls
{
    public const string Machines = "/oferta/wypozyczenie-maszyn";
    public const string Services = "/oferta/uslugi";
    public const string Transport = "/oferta/transport";

    public static string Category(string listPath, string key) => $"{listPath}/{MachineCatalog.BuildSlug(key)}";

    public static string Machine(MachineItem machine) => $"{Machines}/{machine.Slug}";

    public static string Service(ServiceItem service) => $"{Services}/{service.Slug}";

    public static string TransportItem(TransportItem transport) => $"{Transport}/{transport.Slug}";
}
