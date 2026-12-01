using System;
using TheLastGate.Buffs;
using TheLastGate.State;

namespace TheLastGate.Clock;

public sealed class GameClock
{
    public const string Command = "#time";
    public const int FirstRequestTicks = 60;
    public const int ResyncTicks = 10 * 60 * GameTime.TicksPerSecond;
    public const int TimeoutTicks = 100;
    public const int RetryTicks = 100;
    public const int RetryLimit = 2;

    private int nextRequestTick;
    private GameTime? reading;
    private int readingTick;
    private bool requestInFlight;
    private int requestTick;
    private int retriesLeft;
    private int tickNow;

    public GameClock() => Reset();

    public Action<string> Say { get; set; } = _ => { };

    public bool Enabled { get; set; } = true;

    public GameTime? Now => reading?.Advance(tickNow - readingTick);

    public void Reset()
    {
        tickNow = 0;
        reading = null;
        readingTick = 0;
        requestInFlight = false;
        requestTick = 0;
        retriesLeft = RetryLimit;
        nextRequestTick = FirstRequestTicks;
    }

    // True when the line answered the clock's own request and must not reach the chat. A reply the player asked for
    // is shown, but sets the clock all the same.
    public bool Capture(LogLine line)
    {
        if (GameTime.TryParse(line.Text, out var replied))
        {
            reading = replied;
            readingTick = tickNow;
            nextRequestTick = tickNow + ResyncTicks;
            retriesLeft = RetryLimit;
            var asked = requestInFlight;
            requestInFlight = false;
            return asked;
        }

        if (requestInFlight && line.Text == BuffWatch.FloodReply)
        {
            RequestFailed();
            return true;
        }

        return false;
    }

    public void EndOfTick()
    {
        tickNow++;
        if (requestInFlight && tickNow - requestTick > TimeoutTicks)
        {
            RequestFailed();
        }

        if (!Enabled || requestInFlight || tickNow < nextRequestTick)
        {
            return;
        }

        Say(Command);
        requestInFlight = true;
        requestTick = tickNow;
    }

    private void RequestFailed()
    {
        requestInFlight = false;
        if (retriesLeft > 0)
        {
            retriesLeft--;
            nextRequestTick = tickNow + RetryTicks;
        }
        else
        {
            retriesLeft = RetryLimit;
            nextRequestTick = tickNow + ResyncTicks;
        }
    }
}
