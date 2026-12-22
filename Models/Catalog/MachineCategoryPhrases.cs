namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// The form of each equipment category that follows "wynajem", as people type it
/// into Google: "wynajem koparek", "wynajem koparko-ładowarki". Category names in
/// Data/machines.json are nominative plurals ("Koparki"), which made titles such
/// as "Wynajem: Koparki" that match no real query.
/// </summary>
public static class MachineCategoryPhrases
{
    private static readonly Dictionary<string, (string Many, string One)> RentalOf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Koparko ładowarki"] = ("koparko-ładowarek", "koparko-ładowarki"),
        ["Koparko-ładowarki"] = ("koparko-ładowarek", "koparko-ładowarki"),
        ["Minikoparki"] = ("minikoparek", "minikoparki"),
        ["Midikoparki"] = ("midikoparek", "midikoparki"),
        ["Koparki"] = ("koparek", "koparki"),
        ["Mini ładowarki"] = ("miniładowarek", "miniładowarki"),
        ["Miniładowarki"] = ("miniładowarek", "miniładowarki"),
        ["Ładowarki teleskopowe"] = ("ładowarek teleskopowych", "ładowarki teleskopowej"),
        ["Przesiewacze"] = ("przesiewaczy", "przesiewacza"),
        ["Walce"] = ("walców drogowych", "walca drogowego"),
        ["Rozkładarki asfaltu"] = ("rozkładarek asfaltu", "rozkładarki asfaltu"),
        ["Frezarki"] = ("frezarek drogowych", "frezarki drogowej"),
        ["Wozidła"] = ("wozideł", "wozidła"),
        ["Zasilacze pneumatyczne"] = ("zasilaczy pneumatycznych", "zasilacza pneumatycznego"),
        ["Zagęszczarki"] = ("zagęszczarek", "zagęszczarki"),
        ["Ciągniki"] = ("ciągników", "ciągnika"),
    };

    /// <summary>
    /// "koparek" for "Koparki", or null for a category added in the admin panel
    /// that has no entry here yet.
    /// </summary>
    public static string? RentalPhrase(string? categoryKey) => Find(categoryKey)?.Many;

    /// <summary>"koparki" for "Koparki": the same for a single machine.</summary>
    public static string? SingleRentalPhrase(string? categoryKey) => Find(categoryKey)?.One;

    /// <summary>
    /// "Wynajem koparko-ładowarki JCB 4CX": people search for the kind of machine far
    /// more often than for its model. Both the heading and the title of its page.
    /// </summary>
    public static string RentalName(MachineItem machine) => string.Join(' ',
        new[] { "Wynajem", SingleRentalPhrase(machine.CategoryKey), machine.DisplayName }
            .Where(part => !string.IsNullOrEmpty(part)));

    private static (string Many, string One)? Find(string? categoryKey)
    {
        return categoryKey is not null && RentalOf.TryGetValue(categoryKey.Trim(), out var phrases)
            ? phrases
            : null;
    }
}
