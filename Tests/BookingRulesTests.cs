using GamexBusinessPage.Services.Booking;

namespace GamexBusinessPage.Tests;

public sealed class BookingRulesTests
{
    // A Monday.
    private static readonly DateTime Now = new(2027, 3, 1, 9, 0, 0);

    [Theory]
    [InlineData("2027-03-02T06:00", "2027-03-02T17:00")] // tomorrow, whole day
    [InlineData("2027-03-02T16:00", "2027-03-02T17:00")] // last hour
    [InlineData("2027-03-06T07:00", "2027-03-06T14:00")] // the whole Saturday
    [InlineData("2027-03-05T06:00", "2027-03-09T16:00")] // Friday to Tuesday, over a Sunday
    [InlineData("2027-08-28T07:00", "2027-08-28T14:00")] // the last open day
    public void Accepts(string start, string end)
    {
        Assert.Empty(BookingRules.Validate(DateTime.Parse(start), DateTime.Parse(end), Now, byOffice: false));
    }

    [Theory]
    [InlineData("2027-03-01T12:00", "2027-03-01T14:00", "startsAt")] // today
    [InlineData("2027-03-07T06:00", "2027-03-08T16:00", "startsAt")] // starts on Sunday
    [InlineData("2027-03-06T07:00", "2027-03-07T14:00", "endsAt")]   // ends on Sunday
    [InlineData("2027-03-02T05:00", "2027-03-02T10:00", "startsAt")] // before opening
    [InlineData("2027-03-02T10:00", "2027-03-02T18:00", "endsAt")]   // after closing
    [InlineData("2027-03-06T06:00", "2027-03-06T12:00", "startsAt")] // before opening on Saturday
    [InlineData("2027-03-05T10:00", "2027-03-06T15:00", "endsAt")]   // after closing on Saturday
    [InlineData("2027-03-02T10:30", "2027-03-02T12:00", "startsAt")] // half past
    [InlineData("2027-03-02T10:00", "2027-03-02T10:00", "endsAt")]   // no length
    [InlineData("2027-03-02T06:00", "2027-04-01T16:00", "endsAt")]   // 31 days
    [InlineData("2027-08-30T06:00", "2027-08-30T16:00", "startsAt")] // beyond the calendar
    public void Rejects(string start, string end, string field)
    {
        Assert.Equal([field], BookingRules.Validate(DateTime.Parse(start), DateTime.Parse(end), Now, byOffice: false).Keys);
    }

    [Theory]
    [InlineData(6, 8, false)]   // ends when the other starts
    [InlineData(6, 9, true)]
    [InlineData(9, 10, true)]   // inside
    [InlineData(7, 14, true)]   // around
    [InlineData(12, 14, false)] // starts when the other ends
    public void Overlap_with_8_to_12(int start, int end, bool expected)
    {
        var day = Now.Date;
        Assert.Equal(expected, BookingRules.Overlaps(day.AddHours(start), day.AddHours(end), day.AddHours(8), day.AddHours(12)));
    }
}
