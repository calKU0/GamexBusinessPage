using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Booking;
using GamexBusinessPage.Services.Catalog;
using GamexBusinessPage.Services.Security;
using GamexBusinessPage.Services.Seo;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GamexBusinessPage.Pages.Reservations;

/// <summary>The booking calendar. Availability and saving go through the API (booking.js).</summary>
[RequiresBooking]
public sealed class IndexModel : PageModel
{
    private readonly CatalogCache _catalogCache;
    private readonly PolishClock _clock;
    private readonly FormTimestamp _formTimestamp;

    public IndexModel(CatalogCache catalogCache, PolishClock clock, FormTimestamp formTimestamp)
    {
        _formTimestamp = formTimestamp;
        _catalogCache = catalogCache;
        _clock = clock;
    }

    /// <summary>Machine preselected by a link from its own page.</summary>
    [BindProperty(SupportsGet = true, Name = "maszyna")]
    public string? MachineSlug { get; set; }

    public IReadOnlyList<MachineCategory> Categories { get; private set; } = [];

    public int? SelectedMachineId { get; private set; }

    public string FirstDay { get; private set; } = string.Empty;

    public string LastDay { get; private set; } = string.Empty;

    public string FormToken { get; private set; } = string.Empty;

    public void OnGet()
    {
        var catalog = _catalogCache.GetMachineCatalog();

        // Machines without a database key come from the JSON copy, which is served
        // while the database is down. They cannot be booked.
        Categories = catalog.Categories.Where(category => category.Machines.Any(machine => machine.Id > 0)).ToList();
        SelectedMachineId = string.IsNullOrWhiteSpace(MachineSlug) ? null : catalog.FindBySlug(MachineSlug)?.Id;
        FirstDay = BookingRules.FirstDay(_clock.Now).ToString("yyyy-MM-dd");
        LastDay = BookingRules.LastDay(_clock.Now).ToString("yyyy-MM-dd");

        FormToken = _formTimestamp.Create(BookingEndpoints.FormName);

        ViewData["Title"] = "Rezerwacja maszyn budowlanych online | GAMEX Olkusz";
        ViewData["Description"] = "Sprawdź w kalendarzu wolne terminy koparek, walców i innych maszyn budowlanych i zarezerwuj sprzęt online. GAMEX Olkusz, wynajem z operatorem.";
        ViewData["Keywords"] = "rezerwacja maszyn budowlanych, wynajem koparki online, wolne terminy, GAMEX Olkusz";
        ViewData["CanonicalUrl"] = $"{SiteUrls.BaseUrl}/rezerwacje";
    }
}
