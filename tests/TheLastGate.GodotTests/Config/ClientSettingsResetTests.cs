using GdUnit4;
using TheLastGate.Config;
using TheLastGate.Hotkeys;
using TheLastGate.Windows;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Config;

[TestSuite]
[RequireGodotRuntime]
public class ClientSettingsResetTests
{
    private const string MacroId = "macro_1";
    private const string NamesId = "toggle_names_hotkey";

    private static readonly KeyChord MacroKey = new("1", MapKeys.Ctrl | MapKeys.Alt);
    private static readonly KeyChord NamesKey = new("2", MapKeys.Ctrl | MapKeys.Alt);

    [AfterTest]
    public void RestoreTheDefaults() => BindingActions.ResetAll();

    [TestCase]
    public void ResetKeybinds_KeepsTheMacroKeys()
    {
        var settings = BindMacroAndNames();

        settings.Reset(OptionsTab.Keybinds);

        AssertThat(BindingActions.For(MacroId)).IsEqual(MacroKey);
        AssertThat(BindingActions.For(NamesId)).IsEqual(BindingActions.Defaults()[NamesId]);
    }

    [TestCase]
    public void ResetMacros_UnbindsOnlyTheMacroKeys()
    {
        var settings = BindMacroAndNames();

        settings.Reset(OptionsTab.Macros);

        AssertThat(BindingActions.For(MacroId)).IsNull();
        AssertThat(BindingActions.For(NamesId)).IsEqual(NamesKey);
    }

    [TestCase]
    public void TheCursorSize_ResetsWithTheDisplayTabItSitsOn()
    {
        var settings = ClientSettings.Load();
        settings.CursorScale = 2;

        settings.Reset(OptionsTab.General);
        AssertThat(settings.CursorScale).IsEqual(2f);

        settings.Reset(OptionsTab.Display);
        AssertThat(settings.CursorScale).IsEqual(1f);
    }

    [TestCase]
    public void TheDivinerCardHelper_ResetsWithTheExperimentalTab()
    {
        var settings = ClientSettings.Load();
        settings.DivinerCard = true;

        settings.Reset(OptionsTab.General);
        AssertThat(settings.DivinerCard).IsTrue();

        settings.Reset(OptionsTab.Experimental);
        AssertThat(settings.DivinerCard).IsFalse();
    }

    private static ClientSettings BindMacroAndNames()
    {
        var settings = ClientSettings.Load();
        BindingActions.Apply([new BindingChange(MacroId, MacroKey), new BindingChange(NamesId, NamesKey)]);
        return settings;
    }
}
