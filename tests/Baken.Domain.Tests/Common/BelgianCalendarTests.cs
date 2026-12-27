using Baken.Domain.Common;

namespace Baken.Domain.Tests.Common;

public class BelgianCalendarTests
{
    [Fact]
    public void A_month_later_keeps_the_wall_clock_time_across_the_switch_to_summer_time()
    {
        // 10:00 in Brussels on 10 March (UTC+1) becomes 10:00 on 10 April (UTC+2).
        var start = new DateTimeOffset(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

        start.AddBelgianMonth().ShouldBe(new DateTimeOffset(2026, 4, 10, 8, 0, 0, TimeSpan.Zero));
    }

    [Fact]
    public void A_month_after_the_31st_is_the_last_day_of_a_shorter_month()
    {
        var start = new DateTimeOffset(2026, 1, 31, 12, 0, 0, TimeSpan.Zero);

        start.AddBelgianMonth().ShouldBe(new DateTimeOffset(2026, 2, 28, 12, 0, 0, TimeSpan.Zero));
    }
}
