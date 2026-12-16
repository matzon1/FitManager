namespace FitManager.API.Services;

public static class GymClock
{
    private static readonly TimeZoneInfo Perth =
        TimeZoneInfo.FindSystemTimeZoneById("Australia/Perth");

    // Returns the start and end of the current Perth day, in UTC
    public static (DateTime Start, DateTime End) GetDay(DateTime utcNow)
    {
        var perthNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Perth);

        var perthStart = perthNow.Date;
        var perthEnd = perthStart.AddDays(1);

        var convertedStart = TimeZoneInfo.ConvertTimeToUtc(perthStart, Perth);
        var convertedEnd = TimeZoneInfo.ConvertTimeToUtc(perthEnd, Perth);

        return (convertedStart, convertedEnd);
    }

    public static (DateTime Start, DateTime End) GetMonth(DateTime utcNow)
    {
        var perthNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, Perth);
        var perthStart = new DateTime(perthNow.Year, perthNow.Month, 1);
        var perthEnd = perthStart.AddMonths(1);
        var convertedStart = TimeZoneInfo.ConvertTimeToUtc(perthStart, Perth);
        var convertedEnd = TimeZoneInfo.ConvertTimeToUtc(perthEnd, Perth);
        return (convertedStart, convertedEnd);
    }
}