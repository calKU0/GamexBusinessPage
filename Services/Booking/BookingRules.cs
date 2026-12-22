namespace GamexBusinessPage.Services.Booking;

/// <summary>
/// When a machine can be booked. Shared by the API, which enforces the rules, and by
/// the calendar page, which reads them to grey out what the API would refuse.
/// </summary>
public static class BookingRules
{
    /// <summary>Office hours, the same as in the site header: Mon-Sat 6:00-16:00.</summary>
    public const int OpeningHour = 6;

    public const int ClosingHour = 16;

    public const DayOfWeek ClosedDay = DayOfWeek.Sunday;

    /// <summary>The longest single booking, in calendar days.</summary>
    public const int MaxDays = 30;

    /// <summary>How far ahead the calendar is open, in days.</summary>
    public const int HorizonDays = 180;

    /// <summary>The first bookable day: the machine still has to be scheduled and driven over.</summary>
    public static DateTime FirstDay(DateTime now) => now.Date.AddDays(1);

    public static DateTime LastDay(DateTime now) => now.Date.AddDays(HorizonDays);

    /// <summary>
    /// Two periods collide when each starts before the other ends. One that starts
    /// exactly when another ends does not collide. BookingService repeats this
    /// condition in SQL.
    /// </summary>
    public static bool Overlaps(DateTime startA, DateTime endA, DateTime startB, DateTime endB)
    {
        return startA < endB && startB < endA;
    }

    /// <summary>
    /// Problems with the requested period, keyed by the field they belong to. The
    /// office is only held to the basics: it takes unusual bookings by phone.
    /// </summary>
    public static Dictionary<string, string> Validate(DateTime start, DateTime end, DateTime now, bool byOffice)
    {
        var errors = new Dictionary<string, string>();

        if (!IsFullHour(start))
        {
            errors["startsAt"] = "Rezerwacja może zaczynać się o pełnej godzinie.";
        }

        if (!IsFullHour(end))
        {
            errors["endsAt"] = "Rezerwacja może kończyć się o pełnej godzinie.";
        }
        else if (end <= start)
        {
            errors["endsAt"] = "Koniec rezerwacji musi być później niż początek.";
        }

        if (errors.Count > 0 || byOffice)
        {
            return errors;
        }

        if (start.Date < FirstDay(now))
        {
            errors["startsAt"] = "Najbliższy termin do rezerwacji przez stronę to jutro. Jeśli maszyna jest potrzebna dziś, zadzwoń.";
        }
        else if (start.Date > LastDay(now))
        {
            errors["startsAt"] = $"Kalendarz jest otwarty na {HorizonDays} dni do przodu.";
        }
        else if (start.DayOfWeek == ClosedDay)
        {
            errors["startsAt"] = "W niedzielę nie wydajemy maszyn.";
        }
        else if (start.Hour < OpeningHour || start.Hour >= ClosingHour)
        {
            errors["startsAt"] = $"Pracujemy od {OpeningHour}:00 do {ClosingHour}:00.";
        }

        if (end.DayOfWeek == ClosedDay)
        {
            errors["endsAt"] = "W niedzielę nie odbieramy maszyn.";
        }
        else if (end.Hour <= OpeningHour || end.Hour > ClosingHour)
        {
            errors["endsAt"] = $"Pracujemy od {OpeningHour}:00 do {ClosingHour}:00.";
        }
        else if ((end.Date - start.Date).TotalDays >= MaxDays)
        {
            errors["endsAt"] = $"Przez stronę można zarezerwować maksymalnie {MaxDays} dni. Przy dłuższym wynajmie zadzwoń, ustalimy lepszą stawkę.";
        }

        return errors;
    }

    private static bool IsFullHour(DateTime value) => value.TimeOfDay.Ticks % TimeSpan.TicksPerHour == 0;
}
