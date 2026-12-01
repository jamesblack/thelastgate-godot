using TheLastGate.Clock;

namespace TheLastGate.Tests;

public class GameTimeTests
{
    [Fact]
    public void TryParse_ReadsTheTimeReply()
    {
        Assert.True(GameTime.TryParse("It's 14:05 on the 3rd of the 2nd month of the year 52.", out var time));

        Assert.Equal((14, 5, 3, 2, 52), (time.Hour, time.Minute, time.DayOfMonth, time.Month, time.Year));
        Assert.Equal(30, time.DayOfYear);
    }

    [Theory]
    [InlineData("It's 0:00 on the 21st of the 11th month of the year 40.", 0, 0, 21, 11)]
    [InlineData("It's 23:59 on the 1st of the 1st month of the year 40.", 23, 59, 1, 1)]
    [InlineData("It's 7:30 on the 22nd of the 3rd month of the year 40.", 7, 30, 22, 3)]
    public void TryParse_ReadsEveryOrdinal(string text, int hour, int minute, int day, int month)
    {
        Assert.True(GameTime.TryParse(text, out var time));

        Assert.Equal((hour, minute, day, month), (time.Hour, time.Minute, time.DayOfMonth, time.Month));
    }

    [Theory]
    [InlineData("Today is the 3rd day of the Year 52.")]
    [InlineData("It's 14:05 on the 3rd of the 2nd month of the year 52")]
    [InlineData("Bob says: It's 14:05 on the 3rd of the 2nd month of the year 52.")]
    public void TryParse_RejectsOtherLines(string text) => Assert.False(GameTime.TryParse(text, out _));

    [Fact]
    public void Advance_RollsTheMinuteHourAndDay()
    {
        var time = new GameTime(52, 30, 23 * GameTime.TicksPerHour + 59 * GameTime.TicksPerMinute)
            .Advance(GameTime.TicksPerMinute);

        Assert.Equal((31, 0, 0), (time.DayOfYear, time.Hour, time.Minute));
    }

    [Fact]
    public void Advance_PastDay299_StartsTheNextYearOnDay1()
    {
        var time = new GameTime(52, GameTime.LastDayOfYear, GameTime.TicksPerDay - 1).Advance(1);

        Assert.Equal(new GameTime(53, 1, 0), time);
    }

    [Theory]
    [InlineData(0, MoonPhase.New)]
    [InlineData(1, MoonPhase.Waxing)]
    [InlineData(14, MoonPhase.Full)]
    [InlineData(15, MoonPhase.Waning)]
    [InlineData(27, MoonPhase.Waning)]
    [InlineData(28, MoonPhase.New)]
    public void Moon_FollowsTheDayOfTheMonth(int dayOfYear, MoonPhase moon) =>
        Assert.Equal(moon, new GameTime(52, dayOfYear, 0).Moon);

    [Fact]
    public void DaysToNextMoon_CountsToTheFullMoonWhileWaxing()
    {
        var time = new GameTime(52, 2, 0);

        Assert.Equal((12, MoonPhase.Full), (time.DaysToNextMoon, time.NextMoon));
    }

    [Fact]
    public void DaysToNextMoon_CountsToTheNewMoonWhileWaning()
    {
        var time = new GameTime(52, 20, 0);

        Assert.Equal((8, MoonPhase.New), (time.DaysToNextMoon, time.NextMoon));
    }

    [Fact]
    public void DaysToNextMoon_IsZeroOnAMoonDay()
    {
        var time = new GameTime(52, 14, 0);

        Assert.Equal((0, MoonPhase.Full), (time.DaysToNextMoon, time.NextMoon));
    }

    [Theory]
    [InlineData(290, 4, MoonPhase.Full)]
    [InlineData(296, 17, MoonPhase.Full)]
    public void DaysToNextMoon_AcrossTheYearEnd(int dayOfYear, int days, MoonPhase next)
    {
        var time = new GameTime(52, dayOfYear, 0);

        Assert.Equal((days, next), (time.DaysToNextMoon, time.NextMoon));
    }

    [Fact]
    public void TicksToNextMoon_CountsTheRestOfTodayAndTheWholeDaysBetween() =>
        Assert.Equal(
            GameTime.TicksPerDay - 6000 + 11 * GameTime.TicksPerDay,
            new GameTime(52, 2, 6000).TicksToNextMoon);

    [Fact]
    public void TicksToNextMoon_IsZeroOnAMoonDay()
    {
        var time = new GameTime(52, 14, 6000);

        Assert.Equal((0, GameTime.TicksPerDay - 6000), (time.TicksToNextMoon, time.TicksLeftToday));
    }
}
