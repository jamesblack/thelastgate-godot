using GdUnit4;
using Godot;
using TheLastGate.Config;
using TheLastGate.Windows;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Config;

[TestSuite]
[RequireGodotRuntime]
public class ClientSettingsSaveTests
{
    private const string SettingsPath = "user://settings.cfg";

    private byte[]? saved;

    private static string GlobalPath => ProjectSettings.GlobalizePath(SettingsPath);

    [BeforeTest]
    public void KeepTheSavedSettings() => saved = File.Exists(GlobalPath) ? File.ReadAllBytes(GlobalPath) : null;

    [AfterTest]
    public void PutTheSavedSettingsBack()
    {
        if (saved is null)
        {
            File.Delete(GlobalPath);
        }
        else
        {
            File.WriteAllBytes(GlobalPath, saved);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TheGameClock_IsSavedAsGameClockInGeneral(bool isOn)
    {
        var settings = ClientSettings.Load();
        settings[GeneralOption.GameClock] = isOn;

        settings.Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.GetValue("general", "game_clock", !isOn).AsBool()).IsEqual(isOn);
        AssertThat(ClientSettings.Load().GameClock).IsEqual(isOn);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void TheDepotCharacterList_IsSavedAsDepotCharacterListInGeneral(bool isOn)
    {
        var settings = ClientSettings.Load();
        settings[GeneralOption.DepotCharacterList] = isOn;

        settings.Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.GetValue("general", "depot_character_list", !isOn).AsBool()).IsEqual(isOn);
        AssertThat(ClientSettings.Load().DepotCharacterList).IsEqual(isOn);
    }

    [TestCase(GeneralOption.CatalogueSearch, "catalogue_search")]
    [TestCase(GeneralOption.CatalogueUpload, "catalogue_upload")]
    public void TheSharedCatalogueOptions_AreSavedInGeneralAndStartOff(GeneralOption option, string key)
    {
        var settings = ClientSettings.Load();
        AssertThat(GeneralOptions.Rows.First(row => row.Option == option).Default).IsFalse();
        settings[option] = true;

        settings.Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.GetValue("general", key, false).AsBool()).IsTrue();
        AssertThat(ClientSettings.Load()[option]).IsTrue();
    }

    [TestCase]
    public void Save_ErasesTheSpikesMacrosSection()
    {
        var spiked = new ConfigFile();
        spiked.Load(SettingsPath);
        spiked.SetValue("macros", "macro_1", "Play highroller");
        spiked.Save(SettingsPath);

        ClientSettings.Load().Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.HasSection("macros")).IsFalse();
    }

    [TestCase]
    public void TheWindowSize_IsSavedAsWindowSizeInDisplay()
    {
        var settings = ClientSettings.Load();
        settings.WindowSize = new Vector2I(1600, 900);

        settings.Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.GetValue("display", "window_size").AsVector2I()).IsEqual(new Vector2I(1600, 900));
        AssertThat(ClientSettings.Load().WindowSize).IsEqual(new Vector2I(1600, 900));
    }

    [TestCase]
    public void AFileWithoutAWindowSize_LoadsNoWindowSize()
    {
        var file = new ConfigFile();
        file.Load(SettingsPath);
        if (file.HasSectionKey("display", "window_size"))
        {
            file.EraseSectionKey("display", "window_size");
        }

        file.Save(SettingsPath);

        AssertThat(ClientSettings.Load().WindowSize).IsNull();
    }

    [TestCase(true)]
    [TestCase(false)]
    public void WhetherTheWindowIsMaximized_IsSavedAsWindowMaximizedInDisplay(bool maximized)
    {
        var settings = ClientSettings.Load();
        settings.WindowMaximized = maximized;

        settings.Save();
        var file = new ConfigFile();
        file.Load(SettingsPath);

        AssertThat(file.GetValue("display", "window_maximized", !maximized).AsBool()).IsEqual(maximized);
        AssertThat(ClientSettings.Load().WindowMaximized).IsEqual(maximized);
    }
}
