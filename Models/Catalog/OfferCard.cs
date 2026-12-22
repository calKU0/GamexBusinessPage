namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// A card on the machine, service and transport listings, drawn by _OfferCard.cshtml.
/// </summary>
/// <param name="Fact">The one figure worth knowing before opening the page, e.g. the load limit.</param>
public sealed record OfferCard(
    string Url,
    string Title,
    string? Category,
    string? Text,
    string? Fact,
    string? Highlight,
    string? ImagePath,
    string ImageAlt)
{
    public static OfferCard For(MachineItem machine, string url)
    {
        var facts = new[]
        {
            machine.ProductionYear is { } year ? $"Rocznik {year}" : null,
            string.IsNullOrWhiteSpace(machine.Weight) ? null : $"masa {machine.Weight}"
        };

        return new OfferCard(
            url,
            machine.DisplayName,
            machine.CategoryDisplayName,
            machine.DescriptionParagraphs.FirstOrDefault(),
            string.Join(", ", facts.Where(fact => fact is not null)),
            Highlight: null,
            machine.MainImagePath,
            AltFor(machine.MainImagePath, machine.DisplayName, $"{machine.DisplayName} – {machine.CategoryDisplayName} na wynajem w GAMEX Olkusz"));
    }

    public static OfferCard For(ServiceItem service, string url) =>
        For(service, url, fact: null, $"{service.DisplayName} – {service.CategoryDisplayName} wykonywane przez GAMEX Olkusz");

    public static OfferCard For(TransportItem transport, string url) =>
        For(transport, url,
            string.IsNullOrWhiteSpace(transport.WeightLimit) ? null : $"Ładowność {transport.WeightLimit}",
            $"{transport.DisplayName} – {transport.CategoryDisplayName} w ofercie GAMEX Olkusz");

    private static OfferCard For(OfferItem item, string url, string? fact, string imageAlt) =>
        new(url, item.DisplayName, item.CategoryDisplayName, item.Description, fact, item.Highlight, item.MainImagePath, AltFor(item.MainImagePath, item.DisplayName, imageAlt));

    // A stand-in photo shows somebody else's machine or site, so it is not described as ours.
    private static string AltFor(string? path, string name, string own) =>
        SamplePhotos.Find(path) is null ? own : $"{name} – zdjęcie poglądowe";
}
