namespace GamexBusinessPage.Database;

public enum BookingStatus
{
    /// <summary>Sent by the customer, waiting for the office. Already holds the slot.</summary>
    Pending = 0,

    /// <summary>Accepted by the office.</summary>
    Confirmed = 1,

    /// <summary>Cancelled by either side. Frees the slot.</summary>
    Cancelled = 2
}

/// <summary>
/// One machine reserved for one stretch of time. All times are Polish wall-clock
/// time, the same the office and the customer use on the phone.
/// </summary>
public sealed class BookingEntity
{
    public int Id { get; set; }

    /// <summary>
    /// Random key of the customer's own page (/rezerwacja/{token}). There are no
    /// customer accounts: knowing the link from the e-mail is the authorization.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    public int MachineId { get; set; }

    public MachineEntity? Machine { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public BookingStatus Status { get; set; }

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    /// <summary>Where the machine has to be delivered.</summary>
    public string SiteAddress { get; set; } = string.Empty;

    /// <summary>Written by the customer in the booking form.</summary>
    public string? CustomerNote { get; set; }

    /// <summary>Written by the office. Never shown to the customer.</summary>
    public string? AdminNote { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>When the "it is tomorrow" reminder was queued; null when it was not.</summary>
    public DateTime? ReminderQueuedAt { get; set; }

    /// <summary>Stops two people from overwriting each other's edit.</summary>
    public byte[] RowVersion { get; set; } = [];

    public string Reference => $"GX-{CreatedAt:yyyy}-{Id:D4}";

    public string CustomerName => $"{FirstName} {LastName}";
}

/// <summary>
/// An e-mail waiting to be sent. Written in the same transaction as the booking
/// change it announces, so neither a slow nor a dead mail server can lose it.
/// </summary>
public sealed class OutboxEmailEntity
{
    public int Id { get; set; }

    public int BookingId { get; set; }

    public BookingEntity? Booking { get; set; }

    public string ToAddress { get; set; } = string.Empty;

    public string ToName { get; set; } = string.Empty;

    public string? ReplyTo { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string TextBody { get; set; } = string.Empty;

    public string HtmlBody { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime NextAttemptAt { get; set; }

    public int Attempts { get; set; }

    public DateTime? SentAt { get; set; }

    public string? LastError { get; set; }
}
