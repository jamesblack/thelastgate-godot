using GdUnit4;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Characters;
using TheLastGate.Config;
using TheLastGate.Hotkeys;
using TheLastGate.Hud;
using TheLastGate.Procedural;
using TheLastGate.Windows;
using TheLastGate.World;
using static GdUnit4.Assertions;
using Range = Godot.Range;

namespace TheLastGate.GodotTests.Hud;

[TestSuite]
[RequireGodotRuntime]
public class OptionsWindowViewTests
{
    private readonly List<(int Slot, string Text)> macroEdits = [];
    private readonly List<OptionsTab> tabs = [];
    private string[] macroLines = [];
    private ClientSettings settings = null!;
    private OptionsWindowView view = null!;
    private OptionsWindow window = new();

    private static SceneTree Tree => (SceneTree)Engine.GetMainLoop();

    [BeforeTest]
    public async Task ShowTheWindow()
    {
        settings = ClientSettings.Load();
        view = await HudScene.Show<OptionsWindowView>("res://Hud/options_window.tscn");
        window = new OptionsWindow();
        window.Toggle();
        tabs.Clear();
        view.TabChosen += tabs.Add;
        macroLines = ["Play highroller", "High", "Low", "Payout", "", "", "", "", "", ""];
        macroEdits.Clear();
        view.MacroTextChanged += (slot, text) => macroEdits.Add((slot, text));
        Show();
        await Tree.ToSignal(Tree, SceneTree.SignalName.ProcessFrame);
    }

    [AfterTest]
    public void FreeTheWindow() => view.Free();

    [TestCase]
    public void Window_HasNoClassicNodes()
    {
        foreach (var type in (string[])
            [
                nameof(NinePatchRect), nameof(Button), nameof(CheckBox), nameof(HSlider),
                nameof(TabContainer), nameof(PanelContainer),
            ])
        {
            var ours = view.FindChildren("*", type, true, false).Where(node => !node.Name.ToString().StartsWith('_'));
            AssertThat(ours.Count()).IsEqual(0);
        }

        foreach (var label in view.FindChildren("*", nameof(Label), true, false))
        {
            AssertThat(label is HudLabel).IsTrue();
        }
    }

    [TestCase]
    public void SliderRows_ShowTheirOwnLabelsAndRanges()
    {
        foreach (var (row, label, lowest, highest, step) in ((string, string, double, double, double)[])
            [
                ("%VolumeRow", "Audio Volume", 0, 10, 1),
                ("%ScreenGammaRow", "Screen Gamma", 1, 1.2, 0.01),
                ("%WorldGammaRow", "World Gamma", 1, 1.2, 0.01),
                ("%CursorRow", "Cursor Size", 0.5, 4, 0.5),
            ])
        {
            AssertThat(view.GetNode<Label>($"{row}/Line/Text").Text).IsEqual(label);
            var slider = view.GetNode<Range>($"{row}/Line/Slider");
            AssertThat(slider.MinValue).IsEqual(lowest);
            AssertThat(slider.MaxValue).IsEqual(highest);
            AssertThat(slider.Step).IsEqual(step);
        }

        AssertThat(view.GetNode<Label>("%SoundRow/Line/Text").Text).IsEqual("Audio Enabled?");
    }

    [TestCase]
    public void TheGapBesideTheCloseButton_KeepsClicksOffTheWorld()
    {
        var frame = view.GetNode<Control>("Window/Frame").GetGlobalRect();

        AssertThat(ClickThrough.ReachesTheWorldAt(new Vector2(frame.End.X + 0.5f, frame.Position.Y + 5))).IsFalse();
    }

    [TestCase]
    public void Window_KeepsClicksOffTheWorld()
    {
        var frame = view.GetNode<Control>("Window/Frame").GetGlobalRect();

        AssertThat(ClickThrough.ReachesTheWorldAt(frame.Position + new Vector2(2, 2))).IsFalse();
        AssertThat(ClickThrough.ReachesTheWorldAt(frame.End - new Vector2(2, 2))).IsFalse();
        AssertThat(ClickThrough.ReachesTheWorldAt(frame.GetCenter())).IsFalse();
    }

    [TestCase]
    public void ChoosingATab_FiresTabChosen()
    {
        var tab = view.GetNode($"%Pages/Tab{(int)OptionsTab.Keybinds}");

        tab.GetNode<ClickArea>("Click").EmitSignal(ClickArea.SignalName.Released, Variant.From(MapButton.Left));

        AssertThat(tabs).ContainsExactly(OptionsTab.Keybinds);
    }

    [TestCase]
    public void ShowingATab_ShowsItsPage()
    {
        window.Show(OptionsTab.Display);

        Show();

        AssertThat(view.GetNode<CanvasItem>("%Pages/Page/Display").Visible).IsTrue();
        AssertThat(view.GetNode<CanvasItem>("%Pages/Page/General").Visible).IsFalse();
    }

    [TestCase]
    public void Capturing_KeepsTheKeyFromTheGame()
    {
        var key = view.GetNode("%Sections").FindChildren("Key", "", true, false).Cast<KeyButton>().First();
        var id = key.GetParent().GetParent().Name.ToString();
        var captured = new List<string>();
        view.KeyCaptured += chord => captured.Add(id);
        window.StartCapture(id);
        Show();

        AssertThat(key.Waiting).IsTrue();
        Keyboard.Press(Key.F7);

        AssertThat(captured).ContainsExactly(id);
    }

    [TestCase]
    public void Capturing_WaitsForModifiersToBeLetGo()
    {
        var key = view.GetNode("%Sections").FindChildren("Key", "", true, false).Cast<KeyButton>().First();
        var captured = new List<KeyChord>();
        view.KeyCaptured += captured.Add;
        window.StartCapture(key.GetParent().GetParent().Name.ToString());
        Show();

        Keyboard.Hold(Key.Ctrl, MapKeys.Ctrl);
        Keyboard.Hold(Key.Alt, MapKeys.Ctrl | MapKeys.Alt);
        var capturedWhileHeld = captured.Count;
        Keyboard.Release(Key.Alt, MapKeys.Ctrl);
        Keyboard.Release(Key.Ctrl, MapKeys.None);

        AssertThat(capturedWhileHeld).IsEqual(0);
        AssertThat(captured).ContainsExactly(KeyChord.OfModifiers(MapKeys.Ctrl | MapKeys.Alt));
    }

    [TestCase]
    public void ConfirmingReset_TurnsTheButtonRed()
    {
        window.ChooseReset();

        Show();

        var reset = view.GetNode<ProceduralButton>("%Reset");
        AssertThat(reset.Warning).IsTrue();
        AssertThat(reset.GetNode<HudLabel>("Label").Colour).IsEqual(TextColour.Red);
    }

    [TestCase]
    public void ALinkedSetting_HangsFromItsParentWithoutARule()
    {
        var always = view.GetNode<SettingsRow>("%InformationalOptions/" + nameof(GeneralOption.ItemTooltipsAlways));
        var parent = view.GetNode<SettingsRow>("%InformationalOptions/" + nameof(GeneralOption.ItemTooltips));

        AssertThat(always.Tree).IsEqual(SettingsTree.Last);
        AssertThat(always.RuleAbove).IsFalse();
        AssertThat(parent.RuleAbove).IsTrue();
        AssertThat(view.GetNode("%InformationalOptions").GetChild<SettingsRow>(0).RuleAbove).IsFalse();
    }

    [TestCase]
    public void TheRows_LeaveRoomForTheScrollBar()
    {
        var page = view.GetNode<ScrollContainer>("%Pages/Page/General");

        AssertThat(page.GetNode<Control>("Room/Rows").Size.X).IsLessEqual(page.Size.X - 7 - 4);
    }

    [TestCase]
    public void TheGeneralPage_HeadsItsSectionsInOrder()
    {
        var headings = view.GetNode("%Pages/Page/General/Room/Rows")
            .GetChildren()
            .OfType<RuledHeading>()
            .Select(heading => heading.Text);

        AssertThat(headings).ContainsExactly("Chat", "Informational", "Networking", "Miscellaneous");
    }

    [TestCase]
    public void CursorSize_SitsUnderAccessibility()
    {
        var accessibility = view.GetNode("%AccessibilityOptions");

        AssertThat(accessibility.GetChild(accessibility.GetChildCount() - 1).Name.ToString()).IsEqual("CursorRow");
    }

    [TestCase]
    public void MacrosTab_ShowsTenRowsWithTheirLines()
    {
        var rows = view.GetNode("%MacroRows");

        AssertThat(rows.GetChildCount()).IsEqual(Bindings.MacroCount);
        AssertThat(MacroField(0).Text).IsEqual("Play highroller");
        AssertThat(MacroField(3).Text).IsEqual("Payout");
    }

    [TestCase]
    public void TypingInAMacro_FiresMacroTextChanged()
    {
        MacroField(1).EmitSignal(LineEdit.SignalName.TextChanged, "Hi");

        AssertThat(macroEdits).ContainsExactly((1, "Hi"));
    }

    [TestCase]
    public void AFieldBeingTypedIn_IsNotRefreshed()
    {
        var field = MacroField(1);
        field.GrabFocus();
        field.Edit();
        macroLines[1] = "Higher";

        Show();

        AssertThat(field.Text).IsEqual("High");
        AssertThat(MacroField(2).Text).IsEqual("Low");
    }

    [TestCase]
    public void AFocusedFieldNoLongerBeingEdited_IsRefreshed()
    {
        var field = MacroField(1);
        field.GrabFocus();
        field.Edit();
        field.Unedit();
        macroLines[1] = "";

        Show();

        AssertThat(field.Text).IsEqual("");
    }

    [TestCase]
    public void NothingInAMacroRow_StopsTheMouse()
    {
        var row = view.GetNode("%MacroRows").GetChild(0);

        var stopping = row.FindChildren("*", nameof(Control), true, false)
            .OfType<Control>()
            .Where(control => control.MouseFilter == Control.MouseFilterEnum.Stop)
            .Select(control => row.GetPathTo(control).ToString())
            .ToList();

        AssertThat(stopping).IsEmpty();
    }

    [TestCase]
    public void MacroField_BeingTypedIn_IsATextField()
    {
        window.Show(OptionsTab.Macros);
        Show();
        var field = MacroField(0);

        field.GrabFocus();
        field.Edit();

        AssertThat(TextFields.BeingTypedIn(view.GetViewport())).IsSame(field);
    }

    [TestCase]
    public void OnTheMacrosTab_TheFooterShowsTheKeybindHint()
    {
        window.Show(OptionsTab.Macros);

        Show();

        AssertThat(view.GetNode<Label>("%FooterHint").Text).IsEqual("Click a key, then press the new one.");
    }

    private LineEdit MacroField(int slot) =>
        view.GetNode("%MacroRows")
            .GetChild(slot)
            .FindChildren("*", nameof(LineEdit), true, false)
            .OfType<LineEdit>()
            .Single();

    private void Show() => view.ShowOptions(window, settings, new CharacterSettings(), macroLines);
}
