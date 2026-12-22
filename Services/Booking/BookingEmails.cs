using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Models.Contact;
using Microsoft.Extensions.Options;
using System.Globalization;
using System.Net;
using System.Text;

namespace GamexBusinessPage.Services.Booking;

/// <summary>Writes the text of every booking e-mail. Sending is BookingMailWorker's job.</summary>
public sealed class BookingEmails
{
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    private readonly BookingSettings _settings;
    private readonly ContactFormSettings _office;
    private readonly PolishClock _clock;

    public BookingEmails(IOptions<BookingSettings> settings, IOptions<ContactFormSettings> office, PolishClock clock)
    {
        _settings = settings.Value;
        _office = office.Value;
        _clock = clock;
    }

    public string ManageUrl(BookingEntity booking) => $"{_settings.PublicBaseUrl.TrimEnd('/')}/rezerwacja/{booking.Token}";

    // Anyone can type a stranger's address into the form, and also cancel that
    // booking. So these two messages, "received" and "cancelled", repeat nothing
    // the sender typed: the site must not deliver other people's texts.
    public OutboxEmailEntity Received(BookingEntity booking) => ToCustomer(
        booking,
        $"Przyjęliśmy rezerwację {booking.Reference}",
        "Dziękujemy za rezerwację",
        "Termin jest dla Ciebie zablokowany. Sprawdzimy szczegóły i potwierdzimy rezerwację osobnym mailem, zwykle tego samego dnia roboczego. Zadzwonimy też, żeby ustalić stawkę i dojazd.",
        withCustomerText: false);

    public OutboxEmailEntity Confirmed(BookingEntity booking) => ToCustomer(
        booking,
        $"Rezerwacja {booking.Reference} potwierdzona",
        "Rezerwacja potwierdzona",
        "Maszyna będzie na Ciebie czekać w podanym terminie. Na stronie rezerwacji możesz dodać termin do swojego kalendarza.");

    public OutboxEmailEntity Changed(BookingEntity booking) => ToCustomer(
        booking,
        $"Zmiana w rezerwacji {booking.Reference}",
        "Zmieniliśmy Twoją rezerwację",
        "Poniżej aktualne dane rezerwacji. Jeśli coś się nie zgadza, zadzwoń: 601 450 146.");

    public OutboxEmailEntity Cancelled(BookingEntity booking) => ToCustomer(
        booking,
        $"Rezerwacja {booking.Reference} anulowana",
        "Rezerwacja anulowana",
        "Ta rezerwacja została anulowana i termin jest znowu wolny. Jeśli to pomyłka albo szukasz innego terminu, zadzwoń: 601 450 146.",
        withCustomerText: false);

    public OutboxEmailEntity Reminder(BookingEntity booking) => ToCustomer(
        booking,
        $"Przypomnienie o rezerwacji {booking.Reference}",
        "Zbliża się termin rezerwacji",
        "Przypominamy o wynajmie. Upewnij się, że na miejscu jest dojazd dla naczepy.");

    public OutboxEmailEntity OfficeNew(BookingEntity booking) => ToOffice(
        booking,
        $"Nowa rezerwacja {booking.Reference}: {booking.Machine!.DisplayName}",
        "Nowa rezerwacja czeka na potwierdzenie");

    public OutboxEmailEntity OfficeCancelled(BookingEntity booking) => ToOffice(
        booking,
        $"Klient anulował rezerwację {booking.Reference}",
        "Klient anulował rezerwację");

    /// <summary>"pon., 4 stycznia 2027, 6:00 – 16:00", or both dates when they differ.</summary>
    public static string FormatPeriod(DateTime start, DateTime end)
    {
        const string date = "ddd, d MMMM yyyy";
        return start.Date == end.Date
            ? $"{start.ToString(date, Polish)}, {start:H:mm} – {end:H:mm}"
            : $"{start.ToString(date, Polish)}, {start:H:mm} – {end.ToString(date, Polish)}, {end:H:mm}";
    }

    private OutboxEmailEntity ToCustomer(BookingEntity booking, string subject, string heading, string lead, bool withCustomerText = true)
    {
        var name = withCustomerText ? booking.CustomerName : null;
        return Compose(booking, booking.Email, name, _office.RecipientEmail, subject, heading, lead, Rows(booking, withCustomerText), "Zobacz rezerwację", ManageUrl(booking));
    }

    private OutboxEmailEntity ToOffice(BookingEntity booking, string subject, string heading)
    {
        var rows = Rows(booking, withCustomerText: true);
        rows.Insert(1, ("Klient", booking.CustomerName));
        rows.Insert(2, ("Telefon", booking.Phone));
        rows.Insert(3, ("E-mail", booking.Email));

        return Compose(
            booking,
            _office.RecipientEmail,
            _office.RecipientName,
            booking.Email,
            subject,
            heading,
            "Szczegóły poniżej. Rezerwacją zarządzasz w panelu.",
            rows,
            "Otwórz panel rezerwacji",
            $"{_settings.PublicBaseUrl.TrimEnd('/')}/admin/bookings");
    }

    private static List<(string Label, string Value)> Rows(BookingEntity booking, bool withCustomerText)
    {
        var rows = new List<(string, string)>
        {
            ("Numer", booking.Reference),
            ("Maszyna", booking.Machine!.DisplayName),
            ("Termin", FormatPeriod(booking.StartsAt, booking.EndsAt))
        };

        if (!withCustomerText)
        {
            return rows;
        }

        rows.Add(("Miejsce pracy", booking.SiteAddress));
        if (!string.IsNullOrWhiteSpace(booking.CustomerNote))
        {
            rows.Add(("Notatka", booking.CustomerNote));
        }

        return rows;
    }

    private OutboxEmailEntity Compose(
        BookingEntity booking,
        string toAddress,
        string? toName,
        string? replyTo,
        string subject,
        string heading,
        string lead,
        List<(string Label, string Value)> rows,
        string linkText,
        string linkUrl)
    {
        var text = new StringBuilder()
            .AppendLine(heading)
            .AppendLine()
            .AppendLine(lead)
            .AppendLine();
        var htmlRows = new StringBuilder();

        foreach (var (label, value) in rows)
        {
            text.AppendLine($"{label}: {value}");
            htmlRows.Append($"""
                <tr>
                    <td style="padding:8px 12px 8px 0;font-weight:700;width:130px;vertical-align:top;">{Encode(label)}</td>
                    <td style="padding:8px 0;">{Encode(value).Replace("\n", "<br />")}</td>
                </tr>
                """);
        }

        text.AppendLine().AppendLine($"{linkText}: {linkUrl}").AppendLine().AppendLine("GAMEX Olkusz, tel. 601 450 146");

        var now = _clock.Now;
        return new OutboxEmailEntity
        {
            BookingId = booking.Id,
            ToAddress = toAddress,
            ToName = toName ?? string.Empty,
            ReplyTo = replyTo,
            // Machine names come from the admin panel; a line break in a subject
            // would make the message unsendable.
            Subject = subject.ReplaceLineEndings(" "),
            TextBody = text.ToString(),
            HtmlBody = Layout(heading, lead, htmlRows.ToString(), linkText, linkUrl),
            CreatedAt = now,
            NextAttemptAt = now
        };
    }

    // Tables and inline styles, because that is what mail clients still render.
    private static string Layout(string heading, string lead, string rows, string linkText, string linkUrl) => $"""
        <!DOCTYPE html>
        <html lang="pl">
        <body style="margin:0;padding:0;background-color:#f4f6f8;font-family:Arial,Helvetica,sans-serif;color:#1f2937;">
            <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="background-color:#f4f6f8;padding:24px 12px;">
                <tr>
                    <td align="center">
                        <table role="presentation" width="600" cellpadding="0" cellspacing="0" style="max-width:600px;width:100%;background-color:#ffffff;border:1px solid #e5e7eb;border-radius:10px;overflow:hidden;">
                            <tr>
                                <td style="background-color:#0B0D14;border-bottom:4px solid #EF7F1A;padding:20px 24px;">
                                    <p style="margin:0 0 4px;font-size:13px;letter-spacing:2px;color:#F79B23;">GAMEX OLKUSZ</p>
                                    <h1 style="margin:0;font-size:21px;line-height:1.3;color:#ffffff;">{Encode(heading)}</h1>
                                </td>
                            </tr>
                            <tr>
                                <td style="padding:24px;">
                                    <p style="margin:0 0 16px;line-height:1.6;">{Encode(lead)}</p>
                                    <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="border-collapse:collapse;border-top:1px solid #e5e7eb;border-bottom:1px solid #e5e7eb;">
                                        {rows}
                                    </table>
                                    <p style="margin:24px 0 0;">
                                        <a href="{Encode(linkUrl)}" style="display:inline-block;background-color:#EF7F1A;color:#07080D;padding:12px 22px;border-radius:8px;font-weight:700;text-decoration:none;">{Encode(linkText)}</a>
                                    </p>
                                </td>
                            </tr>
                            <tr>
                                <td style="padding:16px 24px;background-color:#f9fafb;color:#6b7280;font-size:13px;line-height:1.5;">
                                    P.P.U.H. „GAMEX” Grzegorz Żurek, Osiek 233, 32-300 Osiek<br />tel. 601 450 146, pon.–sob. 6:00–16:00
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
            </table>
        </body>
        </html>
        """;

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
