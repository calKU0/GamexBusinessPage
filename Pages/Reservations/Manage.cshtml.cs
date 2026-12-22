using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Services.Booking;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GamexBusinessPage.Pages.Reservations;

/// <summary>The customer's own booking, opened with the secret link from the e-mail.</summary>
[RequiresBooking]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ManageModel : PageModel
{
    private readonly BookingService _bookings;

    public ManageModel(BookingService bookings)
    {
        _bookings = bookings;
    }

    public BookingEntity Booking { get; private set; } = null!;

    public bool CanCancel { get; private set; }

    [TempData]
    public string? Message { get; set; }

    [TempData]
    public bool IsError { get; set; }

    public async Task<IActionResult> OnGetAsync(string token)
    {
        var booking = await _bookings.FindByTokenAsync(token);
        if (booking is null)
        {
            return NotFound();
        }

        Booking = booking;
        CanCancel = _bookings.CanCustomerCancel(booking);

        ViewData["Title"] = $"Rezerwacja {booking.Reference} | GAMEX Olkusz";
        ViewData["Robots"] = "noindex, nofollow";
        // The address is the key to the booking, so it must not reach analytics or
        // the sites this page links to.
        ViewData["PrivateUrl"] = true;
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(string token)
    {
        var result = await _bookings.CancelByCustomerAsync(token);
        if (result.Outcome == BookingOutcome.NotFound)
        {
            return NotFound();
        }

        IsError = result.Outcome != BookingOutcome.Ok;
        Message = result.Message ?? "Rezerwacja została anulowana.";
        return RedirectToPage(new { token });
    }
}
