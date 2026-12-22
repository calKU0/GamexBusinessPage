namespace GamexBusinessPage.Services.Booking;

/// <summary>Current time in Poland, whatever time zone the server is set to.</summary>
public sealed class PolishClock
{
    // Older Windows servers do not know the IANA name, only the Windows one.
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Warsaw", out var zone)
        ? zone
        : TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");

    private readonly TimeProvider _timeProvider;

    public PolishClock(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
    }

    /// <summary>To the second, which is all the database keeps.</summary>
    public DateTime Now
    {
        get
        {
            var now = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), Zone).DateTime;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, now.Second);
        }
    }

    public static DateTime ToUtc(DateTime polishTime)
    {
        var time = DateTime.SpecifyKind(polishTime, DateTimeKind.Unspecified);

        // The hour skipped in March exists on no clock; what is meant is the one after it.
        return TimeZoneInfo.ConvertTimeToUtc(Zone.IsInvalidTime(time) ? time.AddHours(1) : time, Zone);
    }

    /// <summary>
    /// Clients send wall-clock time without an offset. A value that does carry one is
    /// converted, so "08:00Z" is not silently taken for eight in the morning in Poland.
    /// </summary>
    public static DateTime Normalize(DateTime value)
    {
        return value.Kind == DateTimeKind.Unspecified
            ? value
            : DateTime.SpecifyKind(TimeZoneInfo.ConvertTime(value, Zone), DateTimeKind.Unspecified);
    }
}
