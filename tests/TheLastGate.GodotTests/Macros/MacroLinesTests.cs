using GdUnit4;
using TheLastGate.Hotkeys;
using TheLastGate.Macros;
using TheLastGate.Net;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Macros;

[TestSuite]
public class MacroLinesTests
{
    private const string Main = "Worldofslaying";
    private const string Alt = "Altchar";

    [TestCase]
    public void For_AnUnknownCharacter_IsTenEmptyLines()
    {
        var lines = new MacroLines().For(Main);

        AssertThat(lines.Count).IsEqual(Bindings.MacroCount);
        AssertThat(lines.All(line => line == "")).IsTrue();
    }

    [TestCase]
    public void Set_CutsTheLineToTheChatLimit()
    {
        var lines = new MacroLines();

        lines.Set(Main, 0, new string('a', ChatPackets.MaxLength + 10));

        AssertThat(lines.For(Main)[0].Length).IsEqual(ChatPackets.MaxLength);
    }

    [TestCase]
    public void Set_MarksChanged_AndClearChangedClearsIt()
    {
        var lines = new MacroLines();

        lines.Set(Main, 1, "High");
        AssertThat(lines.Changed).IsTrue();

        lines.ClearChanged();
        AssertThat(lines.Changed).IsFalse();
        AssertThat(lines.For(Main)[1]).IsEqual("High");
    }

    [TestCase]
    public void Set_TheSameText_LeavesChangedAlone()
    {
        var lines = new MacroLines();
        lines.Set(Main, 1, "High");
        lines.ClearChanged();

        lines.Set(Main, 1, "High");

        AssertThat(lines.Changed).IsFalse();
    }

    [TestCase]
    public void Saved_LeavesOutCharactersWithOnlyEmptyLines()
    {
        var lines = new MacroLines();
        lines.Set(Main, 0, "Play highroller");
        lines.Set(Alt, 0, "Low");
        lines.Set(Alt, 0, "");

        AssertThat(lines.Saved.Keys).ContainsExactly(Main);
    }

    [TestCase]
    public void Clear_EmptiesOnlyThatCharacter()
    {
        var lines = new MacroLines();
        lines.Set(Main, 0, "Play highroller");
        lines.Set(Alt, 3, "Payout");
        lines.ClearChanged();

        lines.Clear(Main);

        AssertThat(lines.For(Main).All(line => line == "")).IsTrue();
        AssertThat(lines.For(Alt)[3]).IsEqual("Payout");
        AssertThat(lines.Changed).IsTrue();
    }

    [TestCase]
    public void Over_ASavedCopy_KeepsTheOtherCharactersSavedLines()
    {
        var saved = new MacroLines();
        saved.Set(Main, 0, "Old");
        saved.Set(Alt, 0, "Low");
        var ours = new MacroLines();
        ours.Set(Main, 0, "Play highroller");

        var merged = ours.Over(saved);

        AssertThat(merged.For(Main)[0]).IsEqual("Play highroller");
        AssertThat(merged.For(Alt)[0]).IsEqual("Low");
    }

    [TestCase]
    public void Over_ASavedCopy_ClearsACharacterClearedHere()
    {
        var saved = new MacroLines();
        saved.Set(Main, 0, "Old");
        var ours = MacroStore.Load(MacroStore.Save(saved))!;
        ours.Clear(Main);

        AssertThat(ours.Over(saved).For(Main)[0]).IsEqual("");
    }

    [TestCase]
    public void Over_AfterClearChanged_ChangesNothing()
    {
        var saved = new MacroLines();
        saved.Set(Alt, 0, "Low");
        var ours = new MacroLines();
        ours.Set(Alt, 0, "Stale");
        ours.ClearChanged();

        AssertThat(ours.Over(saved).For(Alt)[0]).IsEqual("Low");
    }
}
