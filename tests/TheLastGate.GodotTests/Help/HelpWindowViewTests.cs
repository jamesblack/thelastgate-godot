using GdUnit4;
using Godot;
using TheLastGate.GodotTests.Hud;
using TheLastGate.Help;
using TheLastGate.Procedural;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
[RequireGodotRuntime]
public class HelpWindowViewTests
{
    private const string PagePath = "%Pages/Page/";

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
