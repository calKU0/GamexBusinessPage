using GamexBusinessPage.Models.Catalog;
using GamexBusinessPage.Services.Booking;
using GamexBusinessPage.Services.Catalog;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GamexBusinessPage.Pages.Admin;

/// <summary>Shell of the bookings panel; the data comes from /api/admin/bookings.</summary>
[RequiresBooking]
public sealed class BookingsModel : PageModel
{
    private readonly CatalogCache _catalogCache;

    public BookingsModel(CatalogCache catalogCache)
    {
        _catalogCache = catalogCache;
    }

    public IReadOnlyList<MachineCategory> Categories { get; private set; } = [];

    public void OnGet()
    {
        ViewData["Title"] = "Rezerwacje - panel administracyjny";
        Categories = _catalogCache.GetMachineCatalog().Categories.Where(category => category.Machines.Any(machine => machine.Id > 0)).ToList();
    }
}
