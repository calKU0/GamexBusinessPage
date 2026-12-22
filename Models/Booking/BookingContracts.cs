using GamexBusinessPage.Database;
using System.ComponentModel.DataAnnotations;

namespace GamexBusinessPage.Models.Booking;

/// <summary>Customer details, the same whether typed on the site or by the office.</summary>
public abstract class BookingDetails
{
    [Required(ErrorMessage = "Wybierz maszynę.")]
    public int? MachineId { get; set; }

    [Required(ErrorMessage = "Wybierz początek rezerwacji.")]
    public DateTime? StartsAt { get; set; }

    [Required(ErrorMessage = "Wybierz koniec rezerwacji.")]
    public DateTime? EndsAt { get; set; }

    [Required(ErrorMessage = "Podaj imię.")]
    [StringLength(60, ErrorMessage = "Imię może mieć maksymalnie 60 znaków.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj nazwisko.")]
    [StringLength(80, ErrorMessage = "Nazwisko może mieć maksymalnie 80 znaków.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj adres e-mail.")]
    [RegularExpression(@"[^\s@<>(),;:""]+@[^\s@<>(),;:""]+\.[^\s@<>(),;:"".]+", ErrorMessage = "Podaj poprawny adres e-mail.")]
    [StringLength(200, ErrorMessage = "Adres e-mail może mieć maksymalnie 200 znaków.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj numer telefonu.")]
    [RegularExpression(@"\+?[0-9][0-9 \-]{7,18}", ErrorMessage = "Podaj poprawny numer telefonu.")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Podaj miejsce pracy maszyny.")]
    [StringLength(250, ErrorMessage = "Adres może mieć maksymalnie 250 znaków.")]
    public string SiteAddress { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Notatka może mieć maksymalnie 1000 znaków.")]
    public string? CustomerNote { get; set; }
}

/// <summary>Body of POST /api/bookings.</summary>
public sealed class CreateBookingRequest : BookingDetails
{
    /// <summary>Trap for bots: hidden on the page, so only a script fills it in.</summary>
    public string? Website { get; set; }

    /// <summary>Signed note of when the form was opened; see FormTimestamp.</summary>
    public string? FormToken { get; set; }
}

/// <summary>Body of POST and PUT /api/admin/bookings.</summary>
public sealed class SaveBookingRequest : BookingDetails
{
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    [StringLength(1000, ErrorMessage = "Notatka może mieć maksymalnie 1000 znaków.")]
    public string? AdminNote { get; set; }

    /// <summary>Version the form was opened with; see BookingEntity.RowVersion.</summary>
    public byte[]? Version { get; set; }
}

/// <summary>A taken stretch of time, without a word about who took it.</summary>
public sealed record BusyPeriod(DateTime StartsAt, DateTime EndsAt, BookingStatus Status);

public sealed record CreatedBooking(string Reference, string ManageUrl);

public sealed record BookingRow(
    int Id,
    string Reference,
    int MachineId,
    string MachineName,
    DateTime StartsAt,
    DateTime EndsAt,
    BookingStatus Status,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string SiteAddress,
    string? CustomerNote,
    string? AdminNote,
    DateTime CreatedAt,
    byte[] Version)
{
    public static BookingRow From(BookingEntity booking) => new(
        booking.Id,
        booking.Reference,
        booking.MachineId,
        booking.Machine!.DisplayName,
        booking.StartsAt,
        booking.EndsAt,
        booking.Status,
        booking.FirstName,
        booking.LastName,
        booking.Email,
        booking.Phone,
        booking.SiteAddress,
        booking.CustomerNote,
        booking.AdminNote,
        booking.CreatedAt,
        booking.RowVersion);
}

public sealed record BookingPage(IReadOnlyList<BookingRow> Items, int Total, int Page, int PageSize);

/// <summary>
/// Filters, sorting and paging of the admin list, bound from the query string. All
/// nullable: minimal APIs answer 400 when a non-nullable parameter is left out, even
/// if its property has a default.
/// </summary>
public sealed class BookingQuery
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 500;

    public BookingStatus? Status { get; set; }

    public int? MachineId { get; set; }

    /// <summary>Bookings that touch the range, not only those contained in it.</summary>
    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public string? Search { get; set; }

    /// <summary>start (default), created, machine, customer or status.</summary>
    public string? Sort { get; set; }

    public bool? Desc { get; set; }

    public int? Page { get; set; }

    public int? PageSize { get; set; }
}

/// <summary>A booking e-mail that was not delivered. No next attempt means the site has given up on it.</summary>
public sealed record FailedMail(int Id, string ToAddress, string Subject, string? LastError, DateTime? NextAttemptAt);

public sealed record MachineUsage(string MachineName, int Bookings);

public sealed record BookingStatistics(
    int Pending,
    int UpcomingWeek,
    int ThisMonth,
    int CancelledThisMonth,
    IReadOnlyList<MachineUsage> TopMachines);
