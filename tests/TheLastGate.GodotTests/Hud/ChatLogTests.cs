using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.State;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class ChatLogTests
{
    private const int ClassicLineHeight = 9;

    private ChatLog chat = null!;
    private TextLog log = null!;
    private RichTextLabel text = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void ShowTheChat()
    {
        chat = new ChatLog();
        text = new RichTextLabel { Name = "Text", Size = new Vector2(300, 200) };
        chat.AddChild(text);
        Tree.Root.AddChild(chat);
        log = new TextLog();
        chat.Show(log, new ClassicFonts());
    }

    [AfterTest]
    public void CloseTheChat() => chat.Free();

    [TestCase]
    public async Task ALineWithCharactersTheFontLacks_KeepsTheLineHeight()
    {
        log.Add(new LogLine("Hello there", (int)TextColour.Yellow));
        log.Add(new LogLine("Bob: Café üß \u0090 ok", (int)TextColour.Yellow));
        log.Add(new LogLine("After", (int)TextColour.Yellow));
        await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);

        AssertThat(text.GetLineOffset(1)).IsEqual(ClassicLineHeight);
        AssertThat(text.GetLineOffset(2)).IsEqual(2 * ClassicLineHeight);
    }

    [TestCase]
    public void CharactersTheFontLacks_AreShownAsStrayLetters()
    {
        log.Add(new LogLine("Café", (int)TextColour.Yellow));

        var shown = text.GetParsedText();
        AssertThat(shown).StartsWith("Caf");
        AssertThat(shown).HasLength(4);
        AssertThat(UnreadableText.StrayLetters).Contains(shown[3].ToString());
    }
}
