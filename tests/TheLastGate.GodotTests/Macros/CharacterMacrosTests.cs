using GdUnit4;
using TheLastGate.Macros;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Macros;

[TestSuite]
public class CharacterMacrosTests
{
    private const string Main = "Worldofslaying";
    private const string Alt = "Altchar";

    private MacroLines lines = new();
    private int saves;

    [BeforeTest]
    public void StartEmpty()
    {
        lines = new MacroLines();
        saves = 0;
    }

    [TestCase]
    public void Set_ChangesThisCharactersLine_AndSaves()
    {
        var macros = For(Main);

        macros.Set(2, "High");

        AssertThat(macros.Lines[2]).IsEqual("High");
        AssertThat(saves).IsEqual(1);
    }

    [TestCase]
    public void CharacterMacros_LinesAreTheirOwnCharacters()
    {
        var main = For(Main);
        var alt = For(Alt);

        main.Set(0, "Play highroller");

        AssertThat(alt.Lines[0]).IsEqual("");
        AssertThat(main.Lines[0]).IsEqual("Play highroller");
    }

    [TestCase]
    public void LineFor_AMacroKey_IsItsLine()
    {
        var macros = For(Main);
        macros.Set(0, "Play highroller");

        AssertThat(macros.LineFor("macro_1")).IsEqual("Play highroller");
    }

    [TestCase]
    public void LineFor_AnEmptyMacro_IsNull() => AssertThat(For(Main).LineFor("macro_2")).IsNull();

    [TestCase]
    public void LineFor_AnotherBinding_IsNull()
    {
        var macros = For(Main);
        macros.Set(0, "Play highroller");

        AssertThat(macros.LineFor("who_hotkey")).IsNull();
    }

    [TestCase]
    public void Clear_EmptiesEveryLine_AndSaves()
    {
        var macros = For(Main);
        macros.Set(0, "Play highroller");
        macros.Set(3, "Payout");

        macros.Clear();

        AssertThat(macros.Lines.All(line => line == "")).IsTrue();
        AssertThat(saves).IsEqual(3);
    }

    [TestCase]
    public void Lines_FollowTheCharactersCurrentName()
    {
        var name = Main;
        var macros = new CharacterMacros(lines, () => name, () => saves++);
        For(Alt).Set(0, "Low");

        name = Alt;

        AssertThat(macros.Lines[0]).IsEqual("Low");
    }

    private CharacterMacros For(string characterName) => new(lines, () => characterName, () => saves++);
}
