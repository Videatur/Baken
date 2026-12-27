namespace Baken.Domain.Common;

/// <summary>
/// Calendar arithmetic in Brussels time. Servers run in UTC, but "today" and
/// "one month later" are what a Belgian looking at a calendar would say.
/// </summary>
public static class BelgianCalendar
{
    private static readonly TimeZoneInfo Brussels = TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels");

    public static DateTimeOffset ToBelgianTime(this DateTimeOffset moment) => TimeZoneInfo.ConvertTime(moment, Brussels);

    public static DateOnly Today(this TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetUtcNow().ToBelgianTime().DateTime);

    /// <summary>
    /// The same wall-clock time one calendar month later. The UTC offset is looked up again
    /// because summer time may start or end in between.
    /// </summary>
    public static DateTimeOffset AddBelgianMonth(this DateTimeOffset moment)
    {
        var local = moment.ToBelgianTime().DateTime.AddMonths(1);
        return new DateTimeOffset(local, Brussels.GetUtcOffset(local)).ToUniversalTime();
    }
}
