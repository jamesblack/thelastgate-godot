using System.Globalization;
using System.Text.RegularExpressions;

namespace TheLastGate.Clock;

public readonly partial record struct GameTime(int Year, int DayOfYear, int TickOfDay)
{
    public const int TicksPerSecond = 20;
    public const int TicksPerMinute = 100;
    public const int TicksPerHour = 60 * TicksPerMinute;
    public const int TicksPerDay = 24 * TicksPerHour;
    public const int LastDayOfYear = 299;
    public const int DaysPerMonth = 28;
    public const int NewMoonDay = 1;
    public const int FullMoonDay = 15;

    // The server starts a new year on day 1, so day 0 only exists before the first year ends.
    private const int FirstDayOfYear = 1;

    public int Hour => TickOfDay / TicksPerHour;

    public int Minute => TickOfDay % TicksPerHour / TicksPerMinute;

    public int DayOfMonth => DayOfYear % DaysPerMonth + 1;

    public int Month => DayOfYear / DaysPerMonth + 1;

    public MoonPhase Moon => DayOfMonth switch
    {
        NewMoonDay => MoonPhase.New,
        < FullMoonDay => MoonPhase.Waxing,
        FullMoonDay => MoonPhase.Full,
        _ => MoonPhase.Waning,
    };

    public bool MoonInEffect => Moon is MoonPhase.New or MoonPhase.Full;

    public int DaysToNextMoon => NextMoonDay().Days;

    public MoonPhase NextMoon => NextMoonDay().Moon;

    public int TicksToNextMoon => MoonInEffect ? 0 : TicksLeftToday + (DaysToNextMoon - 1) * TicksPerDay;

    public int TicksLeftToday => TicksPerDay - TickOfDay;

    public GameTime Advance(int ticks)
    {
        var year = Year;
        var dayOfYear = DayOfYear;
        var tickOfDay = TickOfDay + ticks;
        while (tickOfDay >= TicksPerDay)
        {
            tickOfDay -= TicksPerDay;
            dayOfYear++;
            if (dayOfYear > LastDayOfYear)
            {
                year++;
                dayOfYear = FirstDayOfYear;
            }
        }

        return new GameTime(year, dayOfYear, tickOfDay);
    }

    public static bool TryParse(string text, out GameTime time)
    {
        var match = TimeReply().Match(text.Trim());
        if (!match.Success)
        {
            time = default;
            return false;
        }

        var hour = Number(match, "hour");
        var minute = Number(match, "minute");
        var day = Number(match, "day");
        var month = Number(match, "month");
        time = new GameTime(
            Number(match, "year"),
            (month - 1) * DaysPerMonth + (day - 1),
            hour * TicksPerHour + minute * TicksPerMinute);
        return true;
    }

    private static int Number(Match match, string group) =>
        int.Parse(match.Groups[group].ValueSpan, CultureInfo.InvariantCulture);

    private (int Days, MoonPhase Moon) NextMoonDay()
    {
        var day = this;
        for (var days = 0; days <= DaysPerMonth * 2; days++)
        {
            if (day.MoonInEffect)
            {
                return (days, day.Moon);
            }

            day = day.Advance(TicksPerDay);
        }

        return (0, Moon);
    }

    [GeneratedRegex(
        @"^It's (?<hour>\d+):(?<minute>\d{2}) on the (?<day>\d+)(?:st|nd|rd|th) of the (?<month>\d+)(?:st|nd|rd|th) month of the year (?<year>\d+)\.$")]
    private static partial Regex TimeReply();
}
