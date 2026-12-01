using GdUnit4;
using Godot;
using TheLastGate.Clock;
using TheLastGate.Hud;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class GameClockViewTests
{
    private static readonly GameTime WidestTime =
        new(52, GameTime.LastDayOfYear, 23 * GameTime.TicksPerHour + 59 * GameTime.TicksPerMinute);

    private GameClockView view = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowThePanel()
    {
        view = GD.Load<PackedScene>("res://Hud/game_clock_view.tscn").Instantiate<GameClockView>();
        Tree.Root.AddChild(view);
        await Frames(2);
    }

    [AfterTest]
    public void CloseThePanel() => view.Free();

    [TestCase]
    public void WithoutATime_ShowsPlaceholdersOfTheSameShape()
    {
        view.ShowTime(new GameTime(52, 2, 0));

        view.ShowTime(null);

        AssertThat(view.Visible).IsTrue();
        AssertThat(view.GetNode<Label>("%TimeText").Text).IsEqual("--:-- Day --, Month --");
        AssertThat(view.GetNode<Label>("%MoonText").Text).IsEqual("Moon in -- days");
        AssertThat(view.GetNode<ClickArea>("%MoonArea")._GetTooltip(Vector2.Zero)).IsEmpty();
    }

    [TestCase]
    public async Task TheWidestTime_FitsOnItsLine()
    {
        view.ShowTime(WidestTime);
        await Frames(2);

        var label = view.GetNode<Label>("%TimeText");
        var width = label.GetThemeFont("font")
            .GetStringSize(label.Text, HorizontalAlignment.Left, -1, label.GetThemeFontSize("font_size"))
            .X;
        AssertThat(label.Text).IsEqual("23:59 Day 20, Month 11");
        AssertThat(width).IsLessEqual(label.Size.X);
    }

    [TestCase]
    public void HoveringTheMoonLine_ShowsTheRealTimeCountdown()
    {
        view.ShowTime(new GameTime(52, 2, 0));

        AssertThat(view.GetNode<ClickArea>("%MoonArea")._GetTooltip(Vector2.Zero))
            .StartsWith("Full moon in 24 h 0 min");
    }

    private static async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
        }
    }
}
