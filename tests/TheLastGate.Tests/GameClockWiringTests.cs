using TheLastGate.Clock;
using TheLastGate.Net;
using TheLastGate.State;

namespace TheLastGate.Tests;

public class GameClockWiringTests
{
    private const int ChunkLength = 15;
    private const string Reply = "It's 14:05 on the 3rd of the 2nd month of the year 52.";

    private readonly TickProcessor processor;
    private readonly List<string> said = [];
    private readonly GameState state = new();

    public GameClockWiringTests()
    {
        state.Clock.Say = said.Add;
        processor = new TickProcessor(state);
    }

    [Fact]
    public void TheClock_AsksAfterLogin()
    {
        EmptyTicks(GameClock.FirstRequestTicks);

        Assert.Equal([GameClock.Command], said);
    }

    [Fact]
    public void TheReply_IsKeptOutOfTheChat()
    {
        EmptyTicks(GameClock.FirstRequestTicks);

        Process(Lines(Reply));

        Assert.Empty(state.Chat.Lines);
        Assert.Equal(14, state.Clock.Now?.Hour);
    }

    [Fact]
    public void ALoginTick_ResetsTheClock()
    {
        Process(Lines(Reply));

        Process(TestCommand.Of(ServerCommand.Tick).Byte(0));

        Assert.Null(state.Clock.Now);
    }

    // Each line goes to the client in pieces of fifteen letters, the last ending the line.
    private static TestCommand[] Lines(params string[] lines) =>
        lines.SelectMany(line => (line + "\n").Chunk(ChunkLength)
                .Select(piece => TestCommand.Of(ServerCommand.Log1).Text(new string(piece), ChunkLength)))
            .ToArray();

    private void EmptyTicks(int count)
    {
        for (var tickIndex = 0; tickIndex < count; tickIndex++)
        {
            Process();
        }
    }

    private void Process(params TestCommand[] commands) => processor.Process(TestCommand.Payload(commands));
}
