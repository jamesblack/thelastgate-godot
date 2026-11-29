using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Procedural;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class OptionRowsTests
{
    private const int PointerProofSize = 1_000_000;

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [TestCase]
    public void OptionRow_ClickTogglesTheBox()
    {
        var row = Show("res://Hud/option_row.tscn");
        var toggles = new List<bool>();
        row.GetNode<ProceduralCheckBox>("Line/Box").Toggled += toggles.Add;

        row._GuiInput(LeftPress());

        AssertThat(toggles).ContainsExactly(true);
        row.Free();
    }

    [TestCase]
    public void OptionRow_HoverFillsTheRow()
    {
        var row = Show("res://Hud/option_row.tscn");

        row.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(row.Fill).IsEqual(ProceduralFill.Selected);
        row.Free();
    }

    [TestCase]
    public void SliderRow_ClickOutsideTheSlider_DoesNothing()
    {
        var row = Show("res://Hud/slider_row.tscn");
        var slider = row.GetNode<ProceduralSlider>("Line/Slider");
        var before = slider.Value;

        row._GuiInput(LeftPress());

        AssertThat(slider.Value).IsEqual(before);
        row.Free();
    }

    [TestCase]
    public void KeybindRow_HoverFillsTheRow()
    {
        var row = Show("res://Hud/keybind_row.tscn");

        row.EmitSignal(Control.SignalName.MouseEntered);

        AssertThat(row.Fill).IsEqual(ProceduralFill.Selected);
        AssertThat(row.GetNode<KeyButton>("Line/Key")).IsNotNull();
        row.Free();
    }

    // Godot counts the pointer as over a row only while the control under it passes the mouse on; one that stops it
    // takes the hover away, and the row never hears the pointer leave from there.
    [TestCase("res://Hud/option_row.tscn")]
    [TestCase("res://Hud/keybind_row.tscn")]
    [TestCase("res://Hud/slider_row.tscn")]
    public void SettingsRow_NothingInsideStopsTheMouse(string path)
    {
        var row = Show(path);

        var stopping = row.FindChildren("*", nameof(Control), true, false)
            .OfType<Control>()
            .Where(control => control.MouseFilter == Control.MouseFilterEnum.Stop)
            .Select(control => row.GetPathTo(control).ToString())
            .ToList();

        AssertThat(stopping).IsEmpty();
        row.Free();
    }

    [TestCase]
    public void SettingsRow_MouseExited_ClearsTheFillWhereverThePointerIs()
    {
        var row = Show("res://Hud/keybind_row.tscn");
        row.Position = new Vector2(-PointerProofSize / 2f, -PointerProofSize / 2f);
        row.Size = new Vector2(PointerProofSize, PointerProofSize);
        row.EmitSignal(Control.SignalName.MouseEntered);

        row.EmitSignal(Control.SignalName.MouseExited);

        AssertThat(row.Fill).IsEqual(ProceduralFill.None);
        row.Free();
    }

    [TestCase]
    public void WarningMark_ShowsTheStyledTooltip()
    {
        var row = Show("res://Hud/option_row.tscn");
        var mark = row.GetNode<WarningMark>("Line/Warning");

        AssertThat(mark.Colour).IsEqual(TextColour.Red);
        var tip = mark._MakeCustomTooltip("Keys are typed into chat.");
        AssertThat(tip).IsInstanceOf<ProceduralTooltip>();
        ((Node)tip!).Free();
        row.Free();
    }

    private static SettingsRow Show(string path)
    {
        var row = GD.Load<PackedScene>(path).Instantiate<SettingsRow>();
        Tree.Root.AddChild(row);
        return row;
    }

    private static InputEventMouseButton LeftPress() =>
        new() { ButtonIndex = MouseButton.Left, Pressed = true, Position = new Vector2(2, 2) };
}
