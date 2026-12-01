using TheLastGate.Buffs;
using TheLastGate.Clock;
using TheLastGate.State;

namespace TheLastGate.Tests;

public class GameClockTests
{
    private const string Reply = "It's 14:05 on the 3rd of the 2nd month of the year 52.";
    private const int FiveAfterTwo = 14 * GameTime.TicksPerHour + 5 * GameTime.TicksPerMinute;

    private readonly GameClock clock;
    private readonly List<string> said = [];

    public GameClockTests() => clock = new GameClock { Say = said.Add };

    [Fact]
    public void AfterLogin_AsksOnceAfterTheFirstRequestDelay()
    {
        Ticks(GameClock.FirstRequestTicks - 1);
        Assert.Empty(said);

        Ticks(1);
        Assert.Equal([GameClock.Command], said);

        Ticks(GameClock.TimeoutTicks - 1);
        Assert.Single(said);
    }

    [Fact]
    public void WhenDisabled_NeverAsks()
    {
        clock.Enabled = false;

        Ticks(GameClock.ResyncTicks);

        Assert.Empty(said);
    }

    [Fact]
    public void TheRequestedReply_IsHiddenAndSetsTheClock()
    {
        AskFirst();

        Assert.True(clock.Capture(Line(Reply)));
        Assert.Equal((14, 5), (clock.Now?.Hour, clock.Now?.Minute));
    }

    [Fact]
    public void Now_IsUnknownBeforeAReading() => Assert.Null(clock.Now);

    [Fact]
    public void Now_AdvancesWithTheTicks()
    {
        AskFirst();
        clock.Capture(Line(Reply));

        Ticks(GameTime.TicksPerMinute);

        Assert.Equal((14, 6), (clock.Now?.Hour, clock.Now?.Minute));
    }

    [Fact]
    public void AnUnaskedReply_IsShownAndSetsTheClock()
    {
        Assert.False(clock.Capture(Line(Reply)));
        Assert.Equal(FiveAfterTwo, clock.Now?.TickOfDay);
    }

    [Fact]
    public void AfterTheTimeout_TheReplyIsShownButStillSetsTheClock()
    {
        AskFirst();
        Ticks(GameClock.TimeoutTicks + 1);

        Assert.False(clock.Capture(Line(Reply)));
        Assert.NotNull(clock.Now);
    }

    [Fact]
    public void AFloodReply_IsHiddenAndRetried()
    {
        AskFirst();

        Assert.True(clock.Capture(Line(BuffWatch.FloodReply)));
        Ticks(GameClock.RetryTicks);

        Assert.Equal([GameClock.Command, GameClock.Command], said);
    }

    [Fact]
    public void AFloodReply_IsTheClocksOnlyWhileItWaits() => Assert.False(clock.Capture(Line(BuffWatch.FloodReply)));

    [Fact]
    public void AnUnrelatedLine_IsNotTaken()
    {
        AskFirst();

        Assert.False(clock.Capture(Line("Bob says: hello")));
    }

    [Fact]
    public void ALostRequest_IsRetriedThenLeftUntilTheNextResync()
    {
        AskFirst();

        Ticks((GameClock.TimeoutTicks + 1 + GameClock.RetryTicks) * (GameClock.RetryLimit + 1));
        Assert.Equal(GameClock.RetryLimit + 1, said.Count);

        Ticks(GameClock.ResyncTicks);
        Assert.Equal(GameClock.RetryLimit + 2, said.Count);
    }

    [Fact]
    public void AfterAReading_AsksAgainEveryTenMinutes()
    {
        AskFirst();
        clock.Capture(Line(Reply));

        Ticks(GameClock.ResyncTicks - 1);
        Assert.Single(said);

        Ticks(1);
        Assert.Equal(2, said.Count);
    }

    [Fact]
    public void AResyncWithinTheSameMinute_ResetsTheClock()
    {
        AskFirst();
        clock.Capture(Line(Reply));
        Ticks(80);

        clock.Capture(Line(Reply));

        Assert.Equal(FiveAfterTwo, clock.Now?.TickOfDay);
    }

    [Fact]
    public void AResyncAMinuteOn_TakesTheReading()
    {
        AskFirst();
        clock.Capture(Line(Reply));
        Ticks(80);

        clock.Capture(Line("It's 14:06 on the 3rd of the 2nd month of the year 52."));

        Assert.Equal(FiveAfterTwo + GameTime.TicksPerMinute, clock.Now?.TickOfDay);
    }

    [Fact]
    public void AResyncFarFromTheClock_IsTakenAsIs()
    {
        AskFirst();
        clock.Capture(Line(Reply));
        Ticks(80);

        clock.Capture(Line("It's 9:00 on the 3rd of the 2nd month of the year 52."));

        Assert.Equal(9 * GameTime.TicksPerHour, clock.Now?.TickOfDay);
    }

    [Fact]
    public void TheLoginTick_ForgetsTheRequest()
    {
        AskFirst();

        clock.Reset();

        Assert.False(clock.Capture(Line(Reply)));
    }

    [Fact]
    public void TheLoginTick_ForgetsTheReading()
    {
        clock.Capture(Line(Reply));

        clock.Reset();

        Assert.Null(clock.Now);
    }

    private static LogLine Line(string text) => new(text, 1);

    private void AskFirst() => Ticks(GameClock.FirstRequestTicks);

    private void Ticks(int count)
    {
        for (var tickIndex = 0; tickIndex < count; tickIndex++)
        {
            clock.EndOfTick();
        }
    }
}
