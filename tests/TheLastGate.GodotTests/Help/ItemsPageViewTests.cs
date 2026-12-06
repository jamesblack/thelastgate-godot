using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Help;
using TheLastGate.Hud;
using TheLastGate.Items.Seen;
using TheLastGate.Procedural;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
[RequireGodotRuntime]
public class ItemsPageViewTests
{
    private const string Cloak = "Cloak of Shadows";
    private const string BraveSword = "Bear's Damascus Dual-Sword of Braveness";
    private const string GodAxe = "Titanium Axe";

    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    private ItemsPageView page = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void ShowThePage()
    {
        page = new ItemsPageView();
        Tree.Root.AddChild(page);
        page.ShowItems(
        [
            Item(Cloak, Morning, ["CanEnchant"], Stat("Willpower", 5)),
            Item(BraveSword, Morning, ["CanWhetstone"], Stat("Weapon Value", 37)),
            Item(BraveSword, Evening, ["CanWhetstone"], Stat("Weapon Value", 39)),
            Item(GodAxe, Evening, []) with { StatsKnown = false, Stats = [], Blessings = ["Kwai"] },
        ]);
    }

    [AfterTest]
    public void FreeThePage() => page.Free();

    [TestCase]
    public void ShowItems_CountsTheNamesShown()
    {
        AssertThat(Texts()).Contains("3 of 3 items");
    }

    [TestCase]
    public void AGeneratedWeapon_ShowsItsBaseNameWithItsAffixesUnderIt()
    {
        AssertThat(Texts()).Contains("Damascus Dual-Sword", "Bear's  of Braveness");
    }

    [TestCase]
    public void AnItemNotSeenPlain_SaysSoAndShowsItsBlessing()
    {
        AssertThat(Texts()).Contains("not seen plain yet", "Kwai");
    }

    [TestCase]
    public void CanBe_UsesTheServersWordsAndColours()
    {
        AssertThat(Label("Enchanted").Colour).IsEqual(TextColour.Purple);
        AssertThat(Label("Whetstoned").Colour).IsEqual(TextColour.Orange);
    }

    [TestCase]
    public void AnItemWithOlderVersions_StartsOnTheLatestWithNothingHighlighted()
    {
        AssertThat(Texts()).Contains("2/2 latest", "39");
        AssertThat(Label("Weapon Value").Colour).IsEqual(TextColour.White);
    }

    [TestCase]
    public void SteppingBack_ShowsTheOlderVersionWithItsChangesInOrange()
    {
        Press(Glyph("<"));

        AssertThat(Texts()).Contains("1/2 older", "37");
        AssertThat(Label("Weapon Value").Colour).IsEqual(TextColour.Orange);
    }

    [TestCase]
    public void SteppingForwardAgain_ReturnsToTheLatest()
    {
        Press(Glyph("<"));

        Press(Glyph(">"));

        AssertThat(Texts()).Contains("2/2 latest");
    }

    [TestCase]
    public void OnTheLatest_TheNewerButtonIsDisabled()
    {
        AssertThat(Glyph(">").Disabled).IsTrue();
        AssertThat(Glyph("<").Disabled).IsFalse();
    }

    [TestCase]
    public void TheForm_StartsClosedWithTheArrowDown()
    {
        AssertThat(NameField().IsVisibleInTree()).IsFalse();
        AssertThat(SearchButton().Arrow).IsEqual(ArrowDirection.Down);
    }

    [TestCase]
    public void PressingSearch_OpensTheFormAndTurnsTheArrowUp()
    {
        Press(SearchButton());

        AssertThat(NameField().IsVisibleInTree()).IsTrue();
        AssertThat(SearchButton().Arrow).IsEqual(ArrowDirection.Up);
    }

    [TestCase]
    public void TypingAName_KeepsOnlyMatchingItems()
    {
        var field = NameField();
        field.Text = "cloak";
        field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);

        AssertThat(Texts()).Contains("1 of 3 items", Cloak);
        AssertThat(Texts()).NotContains("Damascus Dual-Sword");
    }

    private static SeenItem Item(
        string name,
        DateTimeOffset seen,
        string[] canBe,
        params SeenStat[] stats) =>
        new SeenItem(name + seen.Hour, name, true, "", stats, [], [], canBe, [], seen, seen).WithNameParts();

    private static SeenStat Stat(string name, int value) => new(name, "Plain", value, 0, null, "");

    private List<string> Texts() => Shown<Label>().Select(label => label.Text).ToList();

    private HudLabel Label(string text) => Shown<HudLabel>().First(label => label.Text == text);

    private GlyphButton Glyph(string glyph) => Shown<GlyphButton>().First(button => button.Glyph == glyph);

    private ProceduralButton SearchButton() => Shown<ProceduralButton>().First(button => button.Caption == "Search");

    private LineEdit NameField() => All<LineEdit>(page).First(field => field.PlaceholderText == "Name");

    private IEnumerable<T> Shown<T>() where T : Node => All<T>(page).Where(node => !node.IsQueuedForDeletion());

    private static IEnumerable<T> All<T>(Node node) =>
        node.GetChildren().SelectMany(child => child is T match ? All<T>(child).Prepend(match) : All<T>(child));

    private static void Press(Node button) =>
        button.GetNode<ClickArea>("Click").EmitSignal(ClickArea.SignalName.Released, Variant.From(MapButton.Left));
}
