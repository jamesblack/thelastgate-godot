using GdUnit4;
using Godot;
using TheLastGate.GodotTests.Hud;
using TheLastGate.Hud;
using TheLastGate.Procedural;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Procedural;

[TestSuite]
[RequireGodotRuntime]
public class ProceduralMenuTests
{
    private const int Edit = 1;
    private const int Delete = 2;
    private const int ShowOnMap = 3;

    private List<int> chosen = [];
    private ProceduralMenu menu = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void MakeAMenu()
    {
        menu = Load();
        Tree.Root.AddChild(menu);
        chosen = [];
        menu.ItemChosen += chosen.Add;
    }

    [AfterTest]
    public void FreeTheMenu() => menu.Free();

    [TestCase]
    public void ClickItem_RaisesItemChosenAndCloses()
    {
        menu.AddItem("Edit", Edit);
        menu.Popup(new Vector2(10, 10));

        Release(menu, $"Item{Edit}");

        AssertThat(chosen).ContainsExactly(Edit);
        AssertThat(menu.IsOpen).IsFalse();
    }

    [TestCase]
    public void ClickDisabledItem_DoesNothing()
    {
        menu.AddItem("Delete...", Delete, false);
        menu.Popup(new Vector2(10, 10));

        Release(menu, $"Item{Delete}");

        AssertThat(chosen).IsEmpty();
        AssertThat(menu.IsOpen).IsTrue();
    }

    [TestCase]
    public void ClickCheckItem_WithKeepOpen_StaysOpenAndFlipsTheCheck()
    {
        menu.KeepOpenOnCheck = true;
        menu.AddCheckItem("Show on map", ShowOnMap, false);
        menu.Popup(new Vector2(10, 10));

        Release(menu, $"Item{ShowOnMap}");

        AssertThat(chosen).ContainsExactly(ShowOnMap);
        AssertThat(menu.IsOpen).IsTrue();
        AssertThat(menu.GetNode<Control>($"Frame/Scroll/Items/Item{ShowOnMap}/Cells/Check/Mark").Visible).IsTrue();
    }

    [TestCase]
    public void ACheckItem_IsTheSameSizeCheckedOrNot()
    {
        menu.AddCheckItem("Show on map", ShowOnMap, false);
        menu.AddCheckItem("Show labels", Edit, true);

        AssertThat(Check(Edit).GetCombinedMinimumSize()).IsEqual(Check(ShowOnMap).GetCombinedMinimumSize());
    }

    [TestCase]
    public void Escape_Closes()
    {
        menu.AddItem("Edit", Edit);
        menu.Popup(new Vector2(10, 10));

        Keyboard.Press(Key.Escape);

        AssertThat(menu.IsOpen).IsFalse();
    }

    [TestCase]
    public void ClickOutside_ClosesAndIsConsumed()
    {
        var clicks = 0;
        var underneath = new Control { Position = new Vector2(300, 300), Size = new Vector2(100, 100) };
        underneath.GuiInput += _ => clicks++;
        Tree.Root.AddChild(underneath);
        menu.AddItem("Edit", Edit);
        menu.Popup(new Vector2(10, 10));

        Mouse.Click(new Vector2(350, 350));

        AssertThat(menu.IsOpen).IsFalse();
        AssertThat(clicks).IsEqual(0);
        underneath.Free();
    }

    [TestCase]
    public void ClickOutside_KeepsItsReleaseOffTheWorld()
    {
        menu.AddItem("Edit", Edit);
        menu.Popup(new Vector2(10, 10));

        AssertThat(ClickThrough.ReachesTheWorldAt(new Vector2(350, 350))).IsFalse();
        AssertThat(menu.IsOpen).IsFalse();
    }

    [TestCase]
    public void HoverSubmenuRow_OpensTheSubmenu()
    {
        var submenu = Load();
        menu.AddSubmenu("Colour", submenu);
        menu.Popup(new Vector2(10, 10));

        menu.GetNode<ClickArea>("Frame/Scroll/Items/Submenu0/Click").EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(submenu.IsOpen).IsTrue();
    }

    [TestCase]
    public void Popup_NearTheEdge_StaysOnScreen()
    {
        var submenu = Load();
        submenu.AddItem("Use category colour", Edit);
        menu.AddItem("Edit", Edit);
        menu.AddSubmenu("Colour", submenu);
        var screen = menu.GetViewportRect();

        menu.Popup(screen.End - new Vector2(10, 10));
        menu.GetNode<ClickArea>("Frame/Scroll/Items/Submenu0/Click").EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(screen.Encloses(menu.GetGlobalRect())).IsTrue();
        AssertThat(screen.Encloses(submenu.GetGlobalRect())).IsTrue();
    }

    [TestCase]
    public void Lifting_PutsMenusAbovePrompts()
    {
        var window = new Control();
        var deep = new Control();
        window.AddChild(deep);
        var later = Load();
        deep.AddChild(later);
        var prompt = GD.Load<PackedScene>("res://Map/merge_prompt.tscn").Instantiate<Control>();
        window.AddChild(prompt);
        Tree.Root.AddChild(window);

        WindowOverlays.Lift(window);

        var overlays = window.GetNode("Overlays");
        AssertThat(prompt.GetParent()).IsEqual(overlays);
        AssertThat(later.GetParent()).IsEqual(overlays);
        AssertThat(later.GetIndex()).IsGreater(prompt.GetIndex());
        AssertThat(later.TopLevel || prompt.TopLevel).IsFalse();
        window.Free();
    }

    [TestCase]
    public void WithoutARowLimit_ShowsEveryRowWithoutScrolling()
    {
        AddRows(15);

        menu.Popup(new Vector2(10, 10));

        AssertThat(Scroll().VerticalScrollMode).IsEqual(ScrollContainer.ScrollMode.Disabled);
        AssertThat(Scroll().CustomMinimumSize.Y).IsEqual(RowsHeight(15));
    }

    [TestCase]
    public void MoreRowsThanTheLimit_ShowsTheLimitAndScrollsTheRest()
    {
        menu.MaxVisibleRows = 10;
        AddRows(15);

        menu.Popup(new Vector2(10, 10));

        AssertThat(Scroll().VerticalScrollMode).IsEqual(ScrollContainer.ScrollMode.Auto);
        AssertThat(Scroll().CustomMinimumSize.Y).IsEqual(RowsHeight(10));
    }

    [TestCase]
    public void FewerRowsThanTheLimit_DoesNotScroll()
    {
        menu.MaxVisibleRows = 10;
        AddRows(4);

        menu.Popup(new Vector2(10, 10));

        AssertThat(Scroll().VerticalScrollMode).IsEqual(ScrollContainer.ScrollMode.Disabled);
        AssertThat(Scroll().CustomMinimumSize.Y).IsEqual(RowsHeight(4));
    }

    [TestCase]
    public void Popup_StartsAtTheTop()
    {
        menu.MaxVisibleRows = 10;
        AddRows(15);
        menu.Popup(new Vector2(10, 10));
        Scroll().ScrollVertical = 50;

        menu.Popup(new Vector2(10, 10));

        AssertThat(Scroll().ScrollVertical).IsEqual(0);
    }

    private void AddRows(int count)
    {
        for (var row = 0; row < count; row++)
        {
            menu.AddItem($"Choice {row}", row);
        }
    }

    private float RowsHeight(int count) =>
        menu.GetNode("Frame/Scroll/Items")
            .GetChildren()
            .OfType<Control>()
            .Take(count)
            .Sum(row => row.GetCombinedMinimumSize().Y);

    private ScrollContainer Scroll() => menu.GetNode<ScrollContainer>("Frame/Scroll");

    private static ProceduralMenu Load() =>
        GD.Load<PackedScene>("res://Procedural/procedural_menu.tscn").Instantiate<ProceduralMenu>();

    private Control Check(int id) => menu.GetNode<Control>($"Frame/Scroll/Items/Item{id}/Cells/Check");

    private static void Release(ProceduralMenu shown, string row) =>
        shown.GetNode<ClickArea>($"Frame/Scroll/Items/{row}/Click")
            .EmitSignal(ClickArea.SignalName.Released, Variant.From(MapButton.Left));
}
