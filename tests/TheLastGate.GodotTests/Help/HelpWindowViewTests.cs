using GdUnit4;
using Godot;
using TheLastGate.GodotTests.Hud;
using TheLastGate.Help;
using TheLastGate.Hud;
using TheLastGate.Items.Seen;
using TheLastGate.Procedural;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
[RequireGodotRuntime]
public class HelpWindowViewTests
{
    private const string PagePath = "%Pages/Page/";
    private const int ItemsTab = 3;

    private static readonly SeenStat[] TenStats =
        Enumerable.Range(1, 10).Select(stat => new SeenStat($"Stat {stat}", "Plain", stat, 0, null, "")).ToArray();

    private HelpWindowView view = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowTheWindow()
    {
        view = await HudScene.Show<HelpWindowView>("res://Help/help_window.tscn");
        view.ShowWindow(true);
        await NextFrame();
    }

    [AfterTest]
    public void FreeTheWindow() => view.Free();

    [TestCase]
    public void EveryPage_HasAnIndexBesideItsList()
    {
        AssertThat(Captions(Index("EnchantPage")))
            .ContainsExactly(
                "Weapon",
                "Helmet",
                "Chest",
                "Cloak",
                "Gloves",
                "Boots",
                "Any armor",
                "Accessory",
                "Any");
        AssertThat(Captions(Index("TarotPage")).Count).IsEqual(22);
        AssertThat(Captions(Index("CorruptorPage")).Count).IsEqual(10);
    }

    [TestCase]
    public void Enchants_OpenOnChest()
    {
        AssertThat(Lit(Index("EnchantPage"))).IsEqual("Chest");
        AssertThat(Headings("%EnchantRows"))
            .ContainsExactly("Chest only (8)", "Any armor piece (6)", "Any gear (33)");
    }

    [TestCase]
    public async Task ClickingASlot_ShowsItsEnchants()
    {
        await Click(Entry(Index("EnchantPage"), "Weapon"));

        AssertThat(Lit(Index("EnchantPage"))).IsEqual("Weapon");
        AssertThat(Headings("%EnchantRows")).ContainsExactly("Weapon only (6)", "Any gear (33)");
    }

    [TestCase]
    public async Task ClickingAny_ShowsTheEnchantsThatFitAnyGear()
    {
        await Click(Entry(Index("EnchantPage"), "Any"));

        AssertThat(Lit(Index("EnchantPage"))).IsEqual("Any");
        AssertThat(Headings("%EnchantRows")).ContainsExactly("Any gear (33)");
        AssertThat(Rows("%EnchantRows")).IsEqual(33);
    }

    [TestCase]
    public async Task ClickingAnyArmor_ShowsTheEnchantsThatFitAnyArmorPiece()
    {
        await Click(Entry(Index("EnchantPage"), "Any armor"));

        AssertThat(Lit(Index("EnchantPage"))).IsEqual("Any armor");
        AssertThat(Headings("%EnchantRows")).ContainsExactly("Any armor piece (6)");
        AssertThat(Rows("%EnchantRows")).IsEqual(6);
    }

    [TestCase]
    public async Task ClickingACard_ScrollsToIt_AndLightsItUp()
    {
        await ShowPage(1);
        var index = Index("TarotPage");

        await Click(Entry(index, "The Hermit"));

        var scroll = view.GetNode<ScrollContainer>("%TarotScroll");
        var hermit = view.GetNode("%TarotRows")
            .GetChildren()
            .OfType<RuledHeading>()
            .Single(heading => heading.Text == "The Hermit");
        AssertThat(scroll.ScrollVertical).IsEqual((int)hermit.Position.Y);
        AssertThat(Lit(index)).IsEqual("The Hermit");
    }

    [TestCase]
    public async Task ClickingTheLastCard_LightsItUp_ThoughTheListEndsFirst()
    {
        await ShowPage(1);
        var index = Index("TarotPage");

        await Click(Entry(index, "The World"));

        AssertThat(Lit(index)).IsEqual("The World");
    }

    [TestCase]
    public async Task ScrollingToTheEnd_LightsTheLastGroup()
    {
        await ShowPage(2);
        var scroll = view.GetNode<ScrollContainer>("%CorruptorScroll");

        scroll.ScrollVertical = (int)scroll.GetVScrollBar().MaxValue;
        await NextFrame();

        AssertThat(Lit(Index("CorruptorPage"))).IsEqual("Other");
    }

    [TestCase]
    public void Window_KeepsClicksOffTheWorld()
    {
        var frame = view.GetNode<Control>("Window/Frame").GetGlobalRect();

        AssertThat(ClickThrough.ReachesTheWorldAt(frame.GetCenter())).IsFalse();
    }

    [TestCase]
    public async Task TheItemsTab_ListsTheItemSourcesItemsEachTimeTheWindowOpens()
    {
        var source = new FixedItems();
        view.ItemSource = source;
        source.Shown = [Item("Cloak of Shadows")];
        view.ShowWindow(true);
        source.Shown = [Item("Cloak of Shadows"), Item("Titanium Sword")];

        view.ShowWindow(false);
        view.ShowWindow(true);
        await ShowPage(ItemsTab);

        var page = view.GetNode(PagePath).GetChildren().OfType<ItemsPageView>().Single();
        var deadline = Time.GetTicksMsec() + 3000;
        while (!Texts(page).Contains("2 of 2 items") && Time.GetTicksMsec() < deadline)
        {
            await NextFrame();
        }

        AssertThat(page.IsVisibleInTree()).IsTrue();
        AssertThat(Texts(page)).Contains("2 of 2 items", "Titanium Sword");
    }

    [TestCase]
    public async Task TheWindow_StaysOneSizeOnEveryPageAndWithTheSearchFormOpen()
    {
        var frame = view.GetNode<Control>("Window/Frame");
        var firstPage = frame.Size;
        view.ItemSource = new FixedItems
        {
            Shown = Enumerable.Range(1, 25).Select(number => Item($"Ring {number}") with { Stats = TenStats }).ToList(),
        };
        view.ShowWindow(true);
        await ShowPage(ItemsTab);
        var page = view.GetNode(PagePath).GetChildren().OfType<ItemsPageView>().Single();
        foreach (var caption in new[] { "Search", "Add stat filter", "Add stat filter" })
        {
            Press(Buttons(page).First(button => button.Caption == caption));
        }

        await NextFrame();
        await NextFrame();

        AssertThat(frame.Size).IsEqual(firstPage);
    }

    private static IEnumerable<ProceduralButton> Buttons(Node node) =>
        node.GetChildren()
            .SelectMany(child => child is ProceduralButton button
                ? Buttons(child).Prepend(button)
                : Buttons(child));

    private static void Press(Node button) =>
        button.GetNode<ClickArea>("Click").EmitSignal(ClickArea.SignalName.Released, Variant.From(MapButton.Left));

    private static SeenItem Item(string name) =>
        new SeenItem(name, name, true, "", [], [], [], [], [], DateTimeOffset.UnixEpoch, DateTimeOffset.UnixEpoch)
            .WithNameParts();

    private static IEnumerable<string> Texts(Node node) =>
        node.GetChildren().SelectMany(child => child is Label label ? Texts(child).Prepend(label.Text) : Texts(child));

    private static async Task NextFrame() => await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);

    private static List<string> Captions(HelpIndex index) =>
        index.GetChildren().OfType<ProceduralButton>().Select(entry => entry.Caption).ToList();

    private static string Lit(HelpIndex index) =>
        index.GetChildren().OfType<ProceduralButton>().Single(entry => entry.On).Caption;

    private static ProceduralButton Entry(HelpIndex index, string caption) =>
        index.GetChildren().OfType<ProceduralButton>().Single(entry => entry.Caption == caption);

    private static async Task Click(Control control)
    {
        Mouse.Click(control.GetGlobalRect().GetCenter());
        await NextFrame();
    }

    private HelpIndex Index(string page) => view.GetNode(PagePath + page).GetChildren().OfType<HelpIndex>().Single();

    private List<string> Headings(string rows) =>
        view.GetNode(rows).GetChildren().OfType<RuledHeading>().Select(heading => heading.Text).ToList();

    private int Rows(string rows) => view.GetNode(rows).GetChildren().OfType<HelpRow>().Count();

    private async Task ShowPage(int page)
    {
        view.GetNode<ProceduralTabs>("%Pages").Select(page);
        await NextFrame();
        await NextFrame();
    }
}

file sealed class FixedItems : IItemSource
{
    public IReadOnlyList<SeenItem> Shown { get; set; } = [];

    public IReadOnlyList<SeenItem> Items() => Shown;
}
