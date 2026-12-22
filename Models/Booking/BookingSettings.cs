using GamexBusinessPage.Services.Seo;

namespace GamexBusinessPage.Models.Booking;

/// <summary>The "Booking" section of appsettings. Every value has a working default.</summary>
public sealed class BookingSettings
{
    /// <summary>
    /// Address put in front of links in e-mails. Configured rather than taken from
    /// the request, whose Host header can be forged.
    /// </summary>
    public string PublicBaseUrl { get; set; } = SiteUrls.BaseUrl;

    /// <summary>
    /// When set, booking e-mails are written to this folder as .eml files instead of
    /// being sent. Meant for development.
    /// </summary>
    public string? MailPickupDirectory { get; set; }

    /// <summary>Booking attempts allowed from one IP address per window.</summary>
    public int MaxRequestsPerIp { get; set; } = 10;

    public int IpWindowMinutes { get; set; } = 15;

    /// <summary>A form sent sooner after opening than this was filled in by a script.</summary>
    public int MinimumFormSeconds { get; set; } = 3;

    /// <summary>How long an opened form can be sent before it has to be confirmed again.</summary>
    public int FormMaxAgeHours { get; set; } = 12;

    /// <summary>
    /// Unanswered bookings one e-mail address may hold. A pending booking blocks the
    /// machine, so without a limit one person could block the whole fleet.
    /// </summary>
    public int MaxPendingPerEmail { get; set; } = 5;

    /// <summary>How long before the start the customer is reminded.</summary>
    public int ReminderHoursBefore { get; set; } = 24;
}

/// <summary>Whether a database is configured. Without one the site runs as it did before bookings.</summary>
public sealed record BookingFeature(bool IsEnabled);
