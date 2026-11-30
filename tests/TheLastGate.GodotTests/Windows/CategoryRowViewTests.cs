using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.Windows;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Windows;

[TestSuite]
[RequireGodotRuntime]
public class CategoryRowViewTests
{
    private static readonly CategoryRow Note = new(1, false, 0, 0, 0);
    private static readonly Color HoveredLight = new(2.2f, 2.2f, 2.2f);

    private CategoryRowView row = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void ShowARow()
    {
        row = GD.Load<PackedScene>("res://Windows/category_row.tscn").Instantiate<CategoryRowView>();
        Tree.Root.AddChild(row);
    }

    [AfterTest]
    public void FreeTheRow() => row.Free();

    [TestCase]
    public void ALitRow_ShowsItsNameWhite()
    {
        row.Show(Note, new CategoryRowLook("Tavern", null, CategoryRowState.Normal, Lit: true), false);

        AssertThat(Name().Colour).IsEqual(TextColour.White);
    }

    [TestCase]
    public void ALitDimmedRow_StaysDim()
    {
        row.Show(Note, new CategoryRowLook("Tavern", null, CategoryRowState.Dimmed, Lit: true), false);

        AssertThat(Name().Colour).IsEqual(TextColour.Dim);
    }

    [TestCase]
    public void AHighlightedRow_IsRingedNotLitLikeAHoveredOne()
    {
        row.Show(Note, new CategoryRowLook("Tavern", null, CategoryRowState.Normal), false);

        row.Highlighted = true;

        AssertThat(row.Profile).IsEqual("G");
        AssertThat(row.Modulate).IsNotEqual(HoveredLight);
    }

    private HudLabel Name() => row.GetNode<HudLabel>("Cells/Name");
}
