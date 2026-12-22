using GamexBusinessPage.Database;
using GamexBusinessPage.Services.Seo;
using System.Globalization;
using System.Text;

namespace GamexBusinessPage.Services.Booking;

/// <summary>Puts a booking into the customer's own calendar: an .ics file or a Google link.</summary>
public static class BookingCalendarFile
{
    private const string UtcFormat = "yyyyMMdd'T'HHmmss'Z'";

    /// <summary>One event per RFC 5545, which phones, Outlook and Google all open.</summary>
    public static string Build(BookingEntity booking, string manageUrl)
    {
        var ics = new StringBuilder();
        Line(ics, "BEGIN:VCALENDAR");
        Line(ics, "VERSION:2.0");
        Line(ics, "PRODID:-//GAMEX Olkusz//Rezerwacje//PL");
        Line(ics, "METHOD:PUBLISH");
        Line(ics, "BEGIN:VEVENT");
        // A stable UID lets a file downloaded again update the event instead of
        // adding a second one.
        Line(ics, $"UID:booking-{booking.Id}@{SiteUrls.Host}");
        Line(ics, $"DTSTAMP:{Utc(booking.UpdatedAt)}");
        Line(ics, $"DTSTART:{Utc(booking.StartsAt)}");
        Line(ics, $"DTEND:{Utc(booking.EndsAt)}");
        Line(ics, $"SUMMARY:{Escape(Title(booking))}");
        Line(ics, $"LOCATION:{Escape(booking.SiteAddress)}");
        Line(ics, $"DESCRIPTION:{Escape($"Rezerwacja {booking.Reference}\nGAMEX Olkusz, tel. 601 450 146\n{manageUrl}")}");
        Line(ics, booking.Status switch
        {
            BookingStatus.Confirmed => "STATUS:CONFIRMED",
            BookingStatus.Cancelled => "STATUS:CANCELLED",
            _ => "STATUS:TENTATIVE"
        });
        Line(ics, "END:VEVENT");
        Line(ics, "END:VCALENDAR");
        return ics.ToString();
    }

    public static string GoogleUrl(BookingEntity booking)
    {
        return "https://calendar.google.com/calendar/render?action=TEMPLATE"
            + $"&text={Uri.EscapeDataString(Title(booking))}"
            + $"&dates={Utc(booking.StartsAt)}/{Utc(booking.EndsAt)}"
            + $"&location={Uri.EscapeDataString(booking.SiteAddress)}"
            + $"&details={Uri.EscapeDataString($"Rezerwacja {booking.Reference}. GAMEX Olkusz, tel. 601 450 146")}";
    }

    private static string Title(BookingEntity booking) => $"Wynajem: {booking.Machine!.DisplayName}";

    private static string Utc(DateTime polishTime) => PolishClock.ToUtc(polishTime).ToString(UtcFormat, CultureInfo.InvariantCulture);

    private static string Escape(string text)
    {
        return text.ReplaceLineEndings("\n")
            .Replace("\\", "\\\\")
            .Replace(";", "\\;")
            .Replace(",", "\\,")
            .Replace("\n", "\\n");
    }

    /// <summary>The format limits a line to 75 bytes; longer ones continue after a space.</summary>
    private static void Line(StringBuilder ics, string text)
    {
        var used = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            if (used + rune.Utf8SequenceLength > 73)
            {
                ics.Append("\r\n ");
                used = 1;
            }

            ics.Append(rune.ToString());
            used += rune.Utf8SequenceLength;
        }

        ics.Append("\r\n");
    }
}
