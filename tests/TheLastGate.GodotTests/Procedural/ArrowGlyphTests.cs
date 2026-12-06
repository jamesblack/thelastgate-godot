using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Procedural;

[TestSuite]
[RequireGodotRuntime]
public class ArrowGlyphTests
{
    private const int GapToTheFrame = 4;

    private ProceduralButton button = null!;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public void ShowAButton()
    {
        button = GD.Load<PackedScene>("res://Procedural/text_button.tscn").Instantiate<ProceduralButton>();
        Tree.Root.AddChild(button);
    }

    [AfterTest]
    public void FreeTheButton() => button.Free();

    [TestCase]
    public void AButtonWithoutAnArrow_HasNoArrow() =>
        AssertThat(button.GetNodeOrNull("Arrow")).IsNull();

    [TestCase]
    public void Arrow_PointsTheWayAsked()
    {
        button.Arrow = ArrowDirection.Up;

        AssertThat(button.GetNode<ArrowGlyph>("Arrow").Direction).IsEqual(ArrowDirection.Up);
    }

    [TestCase]
    public void Arrow_PutsTheCaptionOnTheLeftAndWidensTheButton()
    {
        var plain = button.GetCombinedMinimumSize().X;

        button.Arrow = ArrowDirection.Down;

        AssertThat(button.GetNode<Label>("Label").HorizontalAlignment).IsEqual(HorizontalAlignment.Left);
        AssertThat(button.GetCombinedMinimumSize().X).IsGreater(plain + ArrowGlyph.Width);
    }

    [TestCase]
    public void Arrow_TakesTheCaptionsColour()
    {
        button.Arrow = ArrowDirection.Down;

        button.Disabled = true;

        AssertThat(button.GetNode<ArrowGlyph>("Arrow").Colour).IsEqual(TextColour.Dim);
    }

    [TestCase]
    public void ClearingTheArrow_HidesIt()
    {
        button.Arrow = ArrowDirection.Down;

        button.Arrow = ArrowDirection.None;

        AssertThat(button.GetNode<ArrowGlyph>("Arrow").Visible).IsFalse();
    }

    [TestCase]
    public void ThePicker_DrawsItsArrowFourPixelsInsideTheFrame()
    {
        var picker = GD.Load<PackedScene>("res://Procedural/picker.tscn").Instantiate<ProceduralPicker>();
        Tree.Root.AddChild(picker);

        var arrow = picker.GetNode<ArrowGlyph>("%Arrow");

        AssertThat(arrow.Direction).IsEqual(ArrowDirection.Down);
        AssertThat(arrow.RightGap + picker.Padding).IsEqual(GapToTheFrame);
        picker.Free();
    }
}
