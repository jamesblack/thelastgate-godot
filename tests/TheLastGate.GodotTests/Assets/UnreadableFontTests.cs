using GdUnit4;
using Godot;
using TheLastGate.Assets;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Assets;

[TestSuite]
[RequireGodotRuntime]
public class UnreadableFontTests
{
    private const int ClassicLineHeight = 9;

    private static readonly string StrayPath =
        Path.Combine(RepositoryFolder.Find(), "data", "fonts", "stray", "stray.ttf");

    [TestCase]
    public void Stray_IsCrispBloodRedAndHasEveryLetterUsed()
    {
        var stray = UnreadableFont.Load(StrayPath)!.Value;
        var file = (FontFile)((FontVariation)stray.Font).BaseFont;

        AssertThat(file.Antialiasing).IsEqual(TextServer.FontAntialiasing.None);
        AssertThat(stray.Tint).IsEqual(UnreadableFont.BloodRed);
        AssertThat(UnreadableText.StrayLetters.All(letter => stray.Font.HasChar(letter))).IsTrue();
    }

    [TestCase]
    public void Stray_NeverMakesAClassicLineTaller()
    {
        var stray = UnreadableFont.Load(StrayPath)!.Value;
        var classic = new ClassicFonts().For(TextColour.Yellow);
        var line = new TextLine();
        line.AddString("Bob: ", classic.Font, classic.Size);
        line.AddString("KXQ", stray.Font, stray.Size);
        line.AddString(" ok", classic.Font, classic.Size);

        AssertThat(line.GetSize().Y).IsEqual(ClassicLineHeight);
    }

    [TestCase]
    public void AMissingFile_LeavesNoFont() =>
        AssertThat(UnreadableFont.Load(Path.Combine(RepositoryFolder.Find(), "missing.ttf"))).IsNull();
}
