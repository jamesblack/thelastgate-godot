using GdUnit4;
using TheLastGate.Hotkeys;
using TheLastGate.Macros;
using TheLastGate.Net;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Macros;

[TestSuite]
public class MacroStoreTests
{
    private const string Main = "Worldofslaying";
    private const string Quoted = "Zoë \"the\" Bold";

    [TestCase]
    public void SaveThenLoad_KeepsEveryCharactersLines()
    {
        var lines = new MacroLines();
        lines.Set(Main, 0, "Play highroller");
        lines.Set(Main, 9, "/who");
        lines.Set(Quoted, 4, "Payout \"now\"");

        var loaded = MacroStore.Load(MacroStore.Save(lines));

        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.For(Main)).ContainsExactly(lines.For(Main));
        AssertThat(loaded.For(Quoted)).ContainsExactly(lines.For(Quoted));
    }

    [TestCase]
    public void Load_Garbage_IsNull()
    {
        AssertThat(MacroStore.Load("not json {")).IsNull();
        AssertThat(MacroStore.Load("")).IsNull();
        AssertThat(MacroStore.Load("[1,2]")).IsNull();
        AssertThat(MacroStore.Load("null")).IsNull();
        AssertThat(MacroStore.Load("""{"version":"x"}""")).IsNull();
    }

    [TestCase]
    public void Load_NewerVersion_IsNull() =>
        AssertThat(MacroStore.Load("""{"version":2,"characters":{}}""")).IsNull();

    [TestCase]
    public void Load_RepairsShortLongAndNullLists()
    {
        var longLine = new string('x', ChatPackets.MaxLength + 5);
        var twelve = string.Join(",", Enumerable.Range(1, 12).Select(number => $"\"{number}\""));
        var json = $$$"""
            {"version":1,"characters":{
              "Short":["a"],
              "Long":[{{{twelve}}}],
              "Holes":[null,"b"],
              "Wide":["{{{longLine}}}"],
              "Missing":null
            }}
            """;

        var loaded = MacroStore.Load(json);

        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.For("Short")).ContainsExactly("a", "", "", "", "", "", "", "", "", "");
        AssertThat(loaded.For("Long")).ContainsExactly("1", "2", "3", "4", "5", "6", "7", "8", "9", "10");
        AssertThat(loaded.For("Holes")).ContainsExactly("", "b", "", "", "", "", "", "", "", "");
        AssertThat(loaded.For("Wide")[0].Length).IsEqual(ChatPackets.MaxLength);
        AssertThat(loaded.For("Missing").Count).IsEqual(Bindings.MacroCount);
    }

    [TestCase]
    public void Load_ALoadedFile_IsNotChanged()
    {
        var lines = new MacroLines();
        lines.Set(Main, 0, "High");

        AssertThat(MacroStore.Load(MacroStore.Save(lines))!.Changed).IsFalse();
    }
}
