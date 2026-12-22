namespace GamexBusinessPage.Services.Seo;

/// <summary>
/// The site's single public address and the old addresses that redirect to it.
/// </summary>
public static class SiteUrls
{
    public const string Host = "gamex-olkusz.pl";

    public const string BaseUrl = "https://" + Host;

    // Pages of the previous version of the site, keyed by the name under /sites/.
    // Google kept requesting them and reported them as 404 in Search Console.
    private static readonly Dictionary<string, string> LegacySitePages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["index"] = "/",
        ["kontakt"] = "/kontakt",
        ["oferta"] = "/oferta",
        ["uslugi"] = "/oferta/uslugi",
        ["transport"] = "/oferta/transport",
        ["realizacje"] = "/realizacje",
        ["dotacja"] = "/dotacja",
    };

    private static readonly string[] LegacyExtensions = { ".html", ".htm", ".php" };

    // Machine pages whose address changed or that were removed from the catalog.
    // Google has them indexed or queued, so they point somewhere useful rather
    // than returning 404. Add an entry whenever a machine is renamed or deleted.
    private static readonly Dictionary<string, string> RetiredMachinePages = new(StringComparer.OrdinalIgnoreCase)
    {
        // "Bomag Bomag BPR 60/65 D" had the brand twice in the model name.
        ["bomag-bomag-bpr-6065-d"] = "/oferta/wypozyczenie-maszyn/bomag-bpr-6065-d",
        // A duplicate entry, removed. Its category lists the remaining compactor.
        ["atlas-copco1"] = "/oferta/wypozyczenie-maszyn?category=Zag%C4%99szczarki",
    };

    /// <summary>
    /// The current path for an address of the old site, or null when the path is
    /// not one of them.
    /// </summary>
    public static string? LegacyRedirect(string? path)
    {
        if (string.IsNullOrEmpty(path) || path == "/")
        {
            return null;
        }

        var trimmed = path.TrimEnd('/');

        foreach (var extension in LegacyExtensions)
        {
            if (trimmed.Equals("/index" + extension, StringComparison.OrdinalIgnoreCase))
            {
                return "/";
            }
        }

        const string machinesPrefix = "/oferta/wypozyczenie-maszyn/";
        if (trimmed.StartsWith(machinesPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return RetiredMachinePages.TryGetValue(trimmed[machinesPrefix.Length..], out var machineTarget)
                ? machineTarget
                : null;
        }

        const string sitesPrefix = "/sites/";
        if (!trimmed.StartsWith(sitesPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var name = trimmed[sitesPrefix.Length..];
        foreach (var extension in LegacyExtensions)
        {
            if (name.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
            {
                name = name[..^extension.Length];
                break;
            }
        }

        return LegacySitePages.TryGetValue(name, out var target) ? target : null;
    }
}
