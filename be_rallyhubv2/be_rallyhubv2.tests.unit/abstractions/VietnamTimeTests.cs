using be_rallyhubv2.domain;

namespace be_rallyhubv2.tests.unit.abstractions;

public class VietnamTimeTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Today_is_already_the_next_day_in_vietnam_late_in_the_utc_evening()
    {
        var utcNow = new DateTimeOffset(2030, 12, 31, 18, 0, 0, TimeSpan.Zero);

        Assert.Equal(new DateOnly(2031, 1, 1), VietnamTime.ToDay(new FixedTime(utcNow)));
    }

    [Fact]
    public void Local_date_and_time_become_utc()
    {
        var utc = VietnamTime.ToUtc(new DateOnly(2030, 12, 1), new TimeOnly(6, 0));

        Assert.Equal(new DateTimeOffset(2030, 11, 30, 23, 0, 0, TimeSpan.Zero), utc);
        Assert.Equal(TimeSpan.Zero, utc.Offset);
    }
}