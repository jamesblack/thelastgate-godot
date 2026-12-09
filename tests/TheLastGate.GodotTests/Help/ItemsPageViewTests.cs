using System.Collections.Concurrent;
using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Help;
using TheLastGate.Hud;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using TheLastGate.Procedural;
using TheLastGate.World;
using static GdUnit4.Assertions;
using static TheLastGate.GodotTests.Items.Catalogue.CatalogueRecords;
using Environment = System.Environment;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
[RequireGodotRuntime]
public class ItemsPageViewTests
{
    private const string Cloak = "Cloak of Shadows";
    private const string BraveSword = "Bear's Damascus Dual-Sword of Braveness";
    private const string GodAxe = "Titanium Axe";
    private const string CloakEffect = "When equipped, 20% of damage taken is dealt to Endurance first.";
    private const string OldEffect = "When equipped, it hums.";

    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    private ItemsPageView page = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowThePage()
    {
        page = new ItemsPageView();
        Tree.Root.AddChild(page);
        page.ShowItems(
        [
            Item(Cloak, Morning, ["CanEnchant"], Stat("Willpower", 5)) with { Effects = [CloakEffect] },
            Item(BraveSword, Morning, ["CanWhetstone"], Stat("Weapon Value", 37)) with { Effects = [OldEffect] },
            Item(BraveSword, Evening, ["CanWhetstone"], Stat("Weapon Value", 39)),
            Item(GodAxe, Evening, []) with { StatsKnown = false, Stats = [], Blessings = ["Kwai"] },
        ]);
        await Until(() => Texts().Contains("3 of 3 items"));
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
    public void AnItemsEffects_ShowAboveItsStatsInPurple()
    {
        AssertThat(Label(CloakEffect).Colour).IsEqual(TextColour.Purple);
        AssertThat(Texts().IndexOf(CloakEffect)).IsLess(Texts().IndexOf("Willpower"));
    }

    [TestCase]
    public void TheFirstStatRow_StaysUnstripedBelowEffects()
    {
        var backing = (PanelContainer)Label("Willpower").GetParent().GetParent();
        AssertThat(backing.GetThemeStylebox("panel")).IsInstanceOf<StyleBoxEmpty>();
    }

    [TestCase]
    public void EachVersion_ShowsOnlyItsOwnEffects()
    {
        AssertThat(Texts()).NotContains(OldEffect);

        Press(Glyph("<"));

        AssertThat(Texts()).Contains(OldEffect);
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
    public async Task TypingAName_KeepsOnlyMatchingItems()
    {
        Type("cloak");

        await Until(() => Texts().Contains("1 of 3 items"));

        AssertThat(Texts()).Contains("1 of 3 items", Cloak);
        AssertThat(Texts()).NotContains("Damascus Dual-Sword");
    }

    [TestCase]
    public async Task Typing_FiltersOnlyOnceTheTypingHasPaused()
    {
        Type("cloak");

        await Seconds(0.1);
        AssertThat(Texts()).Contains("3 of 3 items");

        Type("cloa");
        await Seconds(0.1);
        AssertThat(Texts()).Contains("3 of 3 items");

        await Until(() => Texts().Contains("1 of 3 items"));
        AssertThat(Texts()).Contains("1 of 3 items");
    }

    [TestCase]
    public void ShowItems_FiltersOffTheMainThread()
    {
        page.ShowItems([Item(Cloak, Morning, [])]);

        AssertThat(Texts()).NotContains("1 of 1 items");
    }

    [TestCase]
    public async Task WithTheCatalogue_ShowsItsItemsBesideYourOwn()
    {
        page.Catalogue = new FakeCatalogue(Found(PickAxe));

        await Until(() => Texts().Contains("1 from the shared catalogue."));

        AssertThat(Texts()).Contains("4 of 4 items", "Pick-Axe");
    }

    [TestCase]
    public async Task WhenTheCatalogueIsDown_ShowsYourOwnItemsAndSaysSo()
    {
        page.Catalogue = new FakeCatalogue(CatalogueSearch.Failed(CatalogueStatus.Unavailable));

        await Until(() => Texts().Contains("The shared catalogue isn't available right now."));

        AssertThat(Texts()).Contains("3 of 3 items", Cloak);
    }

    [TestCase]
    public async Task TheCatalogue_IsSearchedOffTheMainThread()
    {
        var mainThread = Environment.CurrentManagedThreadId;
        var catalogue = new FakeCatalogue(Found(PickAxe));
        page.Catalogue = catalogue;

        await Until(() => !catalogue.Threads.IsEmpty);

        AssertThat(catalogue.Threads.Single()).IsNotEqual(mainThread);
    }

    [TestCase]
    public async Task AVersionOnlyOthersHaveSeen_IsMarkedByOthers()
    {
        page.Catalogue = new FakeCatalogue(Found(PickAxe));

        await Until(() => Texts().Contains("Pick-Axe"));

        AssertThat(Texts().Count(text => text == "by others")).IsEqual(1);
    }

    [TestCase]
    public void YourOwnItems_AreNotMarkedByOthers() => AssertThat(Texts()).NotContains("by others");

    [TestCase]
    public void TheSharingStatus_ShowsWhileSharingIsOn()
    {
        page.SharingStatus = "Shared 52 items at 18:17.";

        AssertThat(Texts()).Contains("Shared 52 items at 18:17.");

        page.SharingStatus = null;

        AssertThat(
                Shown<HudLabel>()
                    .Any(label => label.Text.StartsWith("Shared", StringComparison.Ordinal) && label.Visible))
            .IsFalse();
    }

    [TestCase]
    public void WithoutTheCatalogue_SaysNothingAboutIt() =>
        AssertThat(Texts().Any(text => text.Contains("shared catalogue", StringComparison.Ordinal))).IsFalse();

    [TestCase]
    public async Task Typing_SearchesTheCatalogueOnceTheTypingStops()
    {
        var catalogue = new FakeCatalogue(Found(PickAxe));
        page.Catalogue = catalogue;
        await Until(() => catalogue.Searches.Count == 1);

        foreach (var typed in new[] { "p", "pi", "pic" })
        {
            Type(typed);
        }

        await Until(() => catalogue.Searches.Count == 2);
        await Seconds(0.6);
        AssertThat(catalogue.Searches.Select(search => search.Text).ToList()).ContainsExactly("", "pic");
    }

    [TestCase]
    public async Task AnOlderLocalFilter_NeverReplacesTheCataloguesAnswer()
    {
        page.Catalogue = new FakeCatalogue(Found(PickAxe));

        await Until(() => Texts().Contains("1 from the shared catalogue."));
        await Seconds(0.2);

        AssertThat(Texts()).Contains("4 of 4 items", "1 from the shared catalogue.");
    }

    [TestCase]
    public async Task AHiddenPage_SearchesTheCatalogueOnlyOnceItIsShown()
    {
        var catalogue = new FakeCatalogue(Found(PickAxe));
        page.Visible = false;
        page.Catalogue = catalogue;

        await Seconds(0.3);
        AssertThat(catalogue.Searches.Count).IsEqual(0);

        page.Visible = true;
        await Until(() => catalogue.Searches.Count == 1);
        AssertThat(catalogue.Searches.Count).IsEqual(1);
    }

    [TestCase]
    public async Task ManyItems_ShowTwentyAPageWithAPager()
    {
        page.ShowItems(Enumerable.Range(1, 25).Select(number => Item($"Ring {number:00}", Morning, [])).ToList());
        await Until(() => Texts().Contains("Page 1 of 2"));

        AssertThat(Rings()).IsEqual(20);

        Press(Shown<GlyphButton>().Last(button => button.Glyph == ">"));

        AssertThat(Texts()).Contains("Page 2 of 2", "25 of 25 items");
        AssertThat(Rings()).IsEqual(5);
    }

    private int Rings() => Texts().Count(text => text.StartsWith("Ring ", StringComparison.Ordinal));

    private void Type(string text)
    {
        var field = NameField();
        field.Text = text;
        field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
    }

    private static async Task Seconds(double seconds) =>
        await Tree.ToSignal(Tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static CatalogueSearch Found(params SeenItem[] versions) =>
        new(CatalogueStatus.Ok, [new CatalogueRow(versions[0].Name, false, versions)], 1);

    private static async Task Until(Func<bool> condition)
    {
        var deadline = Time.GetTicksMsec() + 3000;
        while (!condition() && Time.GetTicksMsec() < deadline)
        {
            await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
        }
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

    private sealed class FakeCatalogue(CatalogueSearch answer) : IItemCatalogue
    {
        public ConcurrentQueue<ItemFilter> Searches { get; } = [];

        public ConcurrentQueue<int> Threads { get; } = [];

        public Task<CatalogueSearch> Search(
            ItemFilter filter,
            string sortBy,
            bool descending,
            CancellationToken token)
        {
            Threads.Enqueue(Environment.CurrentManagedThreadId);
            Searches.Enqueue(filter);
            return Task.FromResult(answer);
        }
    }
}
