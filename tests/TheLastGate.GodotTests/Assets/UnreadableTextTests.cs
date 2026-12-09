using GdUnit4;
using TheLastGate.Assets;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Assets;

[TestSuite]
public class UnreadableTextTests
{
    private static bool ClassicCanDraw(char character) => character is >= ' ' and <= '\x7f';

    [TestCase]
    public void ReadableText_IsOneReadableRun()
    {
        var runs = UnreadableText.Runs("Hello there", ClassicCanDraw);

        AssertThat(runs).ContainsExactly(new TextRun("Hello there", false));
    }

    [TestCase]
    public void EmptyText_HasNoRuns() => AssertThat(UnreadableText.Runs("", ClassicCanDraw)).IsEmpty();

    [TestCase]
    public void UnreadableCharacters_AreSplitOutInOrder()
    {
        var runs = UnreadableText.Runs("Café üß ok", ClassicCanDraw);

        AssertThat(runs.Select(run => run.Unreadable).ToList()).ContainsExactly(false, true, false, true, false);
        AssertThat(runs[0].Text).IsEqual("Caf");
        AssertThat(runs[2].Text).IsEqual(" ");
        AssertThat(runs[4].Text).IsEqual(" ok");
    }

    [TestCase]
    public void EachUnreadableCharacter_BecomesOneStrayLetter()
    {
        var runs = UnreadableText.Runs("éüß\u0090", ClassicCanDraw);

        AssertThat(runs).HasSize(1);
        AssertThat(runs[0].Text.Length).IsEqual(4);
        AssertThat(runs[0].Text.All(UnreadableText.StrayLetters.Contains)).IsTrue();
    }

    [TestCase]
    public void TheSameLine_ShowsTheSameLettersEveryTime()
    {
        const string line = "Bob: I found éééééé yesterday";

        AssertThat(UnreadableText.Runs(line, ClassicCanDraw)).IsEqual(UnreadableText.Runs(line, ClassicCanDraw));
    }

    [TestCase]
    public void ARepeatedCharacter_IsNotOneLetterRepeated()
    {
        var letters = UnreadableText.Runs(new string('é', 12), ClassicCanDraw)[0].Text;

        AssertThat(letters.Distinct().Count()).IsGreater(1);
    }

    [TestCase]
    public void ACorruptedName_LooksTheSameInAnyLine()
    {
        var alone = UnreadableText.Runs("Jösé", ClassicCanDraw);
        var inChat = UnreadableText.Runs("Bob: hi Jösé, Jösé!", ClassicCanDraw);

        AssertThat(inChat[1].Text).IsEqual(alone[1].Text);
        AssertThat(inChat[3].Text).IsEqual(alone[3].Text);
        AssertThat(inChat[5].Text).IsEqual(alone[1].Text);
    }

    [TestCase]
    public void ControlCharacters_AreLeftAlone()
    {
        var runs = UnreadableText.Runs("a\tb", ClassicCanDraw);

        AssertThat(runs).ContainsExactly(new TextRun("a\tb", false));
    }

    [TestCase]
    public void AFontThatHasTheCharacter_DrawsIt()
    {
        var runs = UnreadableText.Runs("Café", _ => true);

        AssertThat(runs).ContainsExactly(new TextRun("Café", false));
    }
}
