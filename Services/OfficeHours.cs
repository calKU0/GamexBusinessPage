using System.Globalization;
using System.Text.Json;

namespace GamexBusinessPage.Services;

/// <summary>Opening and closing hour of one day.</summary>
public sealed record DayHours(int Opens, int Closes)
{
    /// <summary>"6:00–17:00"</summary>
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Opens}:00–{Closes}:00");
}

/// <summary>
/// When the office works. The pages, structured data, mail and booking rules all read
/// it from here, so the hours are changed in one place.
/// </summary>
public static class OfficeHours
{
    public static readonly DayHours Weekdays = new(6, 17);

    public static readonly DayHours Saturday = new(7, 14);

    /// <summary>The range the calendars show, wide enough for every day.</summary>
    public static readonly int Earliest = Math.Min(Weekdays.Opens, Saturday.Opens);

    public static readonly int Latest = Math.Max(Weekdays.Closes, Saturday.Closes);

    /// <summary>"Pn–Pt 6:00–17:00, Sob 7:00–14:00"</summary>
    public static readonly string Text = $"Pn–Pt {Weekdays}, Sob {Saturday}";

    /// <summary>For the calendar scripts: [opens, closes] by JavaScript day number, null when closed.</summary>
    public static readonly string Json = JsonSerializer.Serialize(
        Enum.GetValues<DayOfWeek>().Select(day => On(day) is { } hours ? new[] { hours.Opens, hours.Closes } : null));

    /// <summary>Hours of a day, or null on Sunday, when the office is closed.</summary>
    public static DayHours? On(DayOfWeek day) => day switch
    {
        DayOfWeek.Sunday => null,
        DayOfWeek.Saturday => Saturday,
        _ => Weekdays
    };
}
