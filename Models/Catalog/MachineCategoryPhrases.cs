namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// The form of each equipment category that follows "wynajem", as people type it
/// into Google: "wynajem koparek", "wynajem koparko-ładowarek". Category names in
/// Data/machines.json are nominative plurals ("Koparki"), which made titles such
/// as "Wynajem: Koparki" that match no real query.
/// </summary>
public static class MachineCategoryPhrases
{
    private static readonly Dictionary<string, string> RentalOf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Koparko ładowarki"] = "koparko-ładowarek",
        ["Koparko-ładowarki"] = "koparko-ładowarek",
        ["Minikoparki"] = "minikoparek",
        ["Midikoparki"] = "midikoparek",
        ["Koparki"] = "koparek",
        ["Mini ładowarki"] = "miniładowarek",
        ["Miniładowarki"] = "miniładowarek",
        ["Ładowarki teleskopowe"] = "ładowarek teleskopowych",
        ["Przesiewacze"] = "przesiewaczy",
        ["Walce"] = "walców drogowych",
        ["Rozkładarki asfaltu"] = "rozkładarek asfaltu",
        ["Frezarki"] = "frezarek drogowych",
        ["Wozidła"] = "wozideł",
        ["Zasilacze pneumatyczne"] = "zasilaczy pneumatycznych",
        ["Zagęszczarki"] = "zagęszczarek",
        ["Ciągniki"] = "ciągników",
    };

    /// <summary>
    /// "koparek" for "Koparki", or null for a category added in the admin panel
    /// that has no entry here yet.
    /// </summary>
    public static string? RentalPhrase(string? categoryKey)
    {
        return categoryKey is not null && RentalOf.TryGetValue(categoryKey.Trim(), out var phrase)
            ? phrase
            : null;
    }
}
