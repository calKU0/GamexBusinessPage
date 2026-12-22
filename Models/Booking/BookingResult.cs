using GamexBusinessPage.Database;

namespace GamexBusinessPage.Models.Booking;

public enum BookingOutcome
{
    Ok,
    NotFound,
    Invalid,

    /// <summary>The slot is taken, or somebody changed the booking in the meantime.</summary>
    Conflict
}

public sealed record BookingResult(
    BookingOutcome Outcome,
    BookingEntity? Booking = null,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Errors = null)
{
    public static BookingResult Ok(BookingEntity booking) => new(BookingOutcome.Ok, booking);

    public static BookingResult NotFound() => new(BookingOutcome.NotFound, Message: "Nie znaleziono rezerwacji.");

    public static BookingResult Invalid(IReadOnlyDictionary<string, string> errors) => new(BookingOutcome.Invalid, Errors: errors);

    public static BookingResult Invalid(string field, string message) => Invalid(new Dictionary<string, string> { [field] = message });

    public static BookingResult Conflict(string message) => new(BookingOutcome.Conflict, Message: message);
}
