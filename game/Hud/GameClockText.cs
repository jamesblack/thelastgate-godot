using System;
using System.Diagnostics;
using TheLastGate.Clock;

namespace TheLastGate.Hud;

public static class GameClockText
{
    public const string NoTime = "--:-- Day --, Month --";
    public const string NoMoon = "Moon in -- days";

    private const int TicksPerRealMinute = 60 * GameTime.TicksPerSecond;
    private const int MinutesPerHour = 60;

    public static string Time(GameTime time) =>
        $"{time.Hour:00}:{time.Minute:00} Day {time.DayOfMonth}, Month {time.Month}";

    public static string Moon(GameTime time) =>
        time.MoonInEffect
            ? $"{Name(time.Moon)} today"
            : $"{Name(time.NextMoon)} in {time.DaysToNextMoon} {(time.DaysToNextMoon == 1 ? "day" : "days")}";

    public static string MoonTooltip(GameTime time, DateTime localNow, IFormatProvider culture)
    {
        var countdown = time.MoonInEffect
            ? $"{Name(time.Moon)} ends in {RealTime(time.TicksLeftToday, localNow, culture)}"
            : $"{Name(time.NextMoon)} in {RealTime(time.TicksToNextMoon, localNow, culture)}";
        return $"{countdown}\n{Bonuses(time.MoonInEffect ? time.Moon : time.NextMoon)}";
    }

    private static string RealTime(int ticks, DateTime localNow, IFormatProvider culture)
    {
        var minutes = ticks / TicksPerRealMinute;
        if (minutes == 0)
        {
            return "less than a minute";
        }

        var span = minutes < MinutesPerHour
            ? $"{minutes} min"
            : $"{minutes / MinutesPerHour} h {minutes % MinutesPerHour} min";
        var startsAt = localNow.AddSeconds((double)ticks / GameTime.TicksPerSecond);
        return $"{span} (at {startsAt.ToString("t", culture)})";
    }

    private static string Name(MoonPhase moon) => moon switch
    {
        MoonPhase.New => "New moon",
        MoonPhase.Full => "Full moon",
        MoonPhase.Waxing or MoonPhase.Waning => throw new UnreachableException(),
        _ => throw new UnreachableException(),
    };

    private static string Bonuses(MoonPhase moon) => moon switch
    {
        MoonPhase.New => "+0.10 spell mod\n100% faster regeneration",
        MoonPhase.Full => "+0.15 spell mod\n50% faster regeneration",
        MoonPhase.Waxing or MoonPhase.Waning => throw new UnreachableException(),
        _ => throw new UnreachableException(),
    };
}
