using System.Text.Json;
using GdUnit4;
using TheLastGate.Hotkeys;
using TheLastGate.Macros;
using TheLastGate.Net;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Macros;

[TestSuite]
public class MacroLinesTests
{
    [TestCase]
    public void Empty_IsTenEmptyLines()
    {
        var lines = MacroLines.Empty().Lines;

        AssertThat(lines.Count).IsEqual(Bindings.MacroCount);
        AssertThat(lines.All(line => line == "")).IsTrue();
    }

    [TestCase]
    public void Set_CutsTheLineToTheChatLimit()
    {
        var macros = MacroLines.Empty();

        macros.Set(0, new string('a', ChatPackets.MaxLength + 10));

        AssertThat(macros.Lines[0].Length).IsEqual(ChatPackets.MaxLength);
    }

    [TestCase]
    public void Set_MarksChanged_AndClearChangedClearsIt()
    {
        var macros = MacroLines.Empty();

        macros.Set(1, "High");
        AssertThat(macros.Changed).IsTrue();

        macros.ClearChanged();
        AssertThat(macros.Changed).IsFalse();
        AssertThat(macros.Lines[1]).IsEqual("High");
    }

    [TestCase]
    public void Set_TheSameText_LeavesChangedAlone()
    {
        var macros = MacroLines.Empty();
        macros.Set(1, "High");
        macros.ClearChanged();

        macros.Set(1, "High");

        AssertThat(macros.Changed).IsFalse();
    }

    [TestCase]
    public void Clear_EmptiesEveryLine_AndMarksChanged()
    {
        var macros = MacroLines.Empty();
        macros.Set(0, "Play highroller");
        macros.Set(3, "Payout");
        macros.ClearChanged();

        macros.Clear();

        AssertThat(macros.Lines.All(line => line == "")).IsTrue();
        AssertThat(macros.Changed).IsTrue();
    }

    [TestCase]
    public void LineFor_AMacroKey_IsItsLine()
    {
        var macros = MacroLines.Empty();
        macros.Set(0, "Play highroller");

        AssertThat(macros.LineFor("macro_1")).IsEqual("Play highroller");
    }

    [TestCase]
    public void LineFor_AnEmptyMacro_IsNull() => AssertThat(MacroLines.Empty().LineFor("macro_2")).IsNull();

    [TestCase]
    public void LineFor_AnotherBinding_IsNull()
    {
        var macros = MacroLines.Empty();
        macros.Set(0, "Play highroller");

        AssertThat(macros.LineFor("who_hotkey")).IsNull();
    }

    [TestCase]
    public void ToJsonThenFromJson_KeepsEveryLine()
    {
        var macros = MacroLines.Empty();
        macros.Set(0, "Play highroller");
        macros.Set(4, "Zoë \"the\" Bold");
        macros.Set(9, "/who");

        var loaded = MacroLines.FromJson(macros.ToJson());

        AssertThat(loaded.Lines).ContainsExactly(macros.Lines);
        AssertThat(loaded.Changed).IsFalse();
    }

    [TestCase]
    public void FromJson_RepairsShortLongAndNullLists()
    {
        var longLine = new string('x', ChatPackets.MaxLength + 5);
        var twelve = string.Join(",", Enumerable.Range(1, 12).Select(number => $"\"{number}\""));

        AssertThat(Load("""["a"]""").Lines).ContainsExactly("a", "", "", "", "", "", "", "", "", "");
        AssertThat(Load($"[{twelve}]").Lines).ContainsExactly("1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
        AssertThat(Load("""[null,"b",3]""").Lines).ContainsExactly("", "b", "", "", "", "", "", "", "", "");
        AssertThat(Load($"[\"{longLine}\"]").Lines[0].Length).IsEqual(ChatPackets.MaxLength);
        AssertThat(Load("null").Lines.Count).IsEqual(Bindings.MacroCount);
        AssertThat(Load("""{"a":1}""").Lines.Count).IsEqual(Bindings.MacroCount);
    }

    private static MacroLines Load(string json)
    {
        using var document = JsonDocument.Parse(json);
        return MacroLines.FromJson(document.RootElement);
    }
}
