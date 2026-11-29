using System.Text.Json;
using GdUnit4;
using TheLastGate.Net;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Saves;

[TestSuite]
[RequireGodotRuntime]
public class CharacterFileTests
{
    private const int Port = 5555;
    private const uint MainNumber = 12345;
    private const uint AltNumber = 777;
    private const string MainName = "Worldofniten";
    private const string AltName = "Altchar";

    private static readonly CharacterId Main = new(MainNumber, MainName);
    private static readonly CharacterId Alt = new(AltNumber, AltName);

    private ServerAddress server = null!;

    private string OwnPath => TestCharacterData.PathOf(TestCharacterData.Prefix, server);

    private string ImportPath => TestCharacterData.PathOf(TestCharacterData.ImportPrefix, server);

    [BeforeTest]
    public void UseAFreshServer() => server = new ServerAddress($"saves-{Guid.NewGuid():N}.invalid", "", Port);

    [AfterTest]
    public void DeleteItsFiles()
    {
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(OwnPath)!, $"*{server.Host}*"))
        {
            File.Delete(file);
        }
    }

    [TestCase]
    public void SaveThenOpenAgain_KeepsTheCharactersData()
    {
        Write(Main, "kept");

        AssertThat(Open(Main).Data.Text).IsEqual("kept");
    }

    [TestCase]
    public void TheFile_KeysByNumberAndLabelsWithTheName()
    {
        Write(Main, "kept");

        var entry = Entry(MainNumber);

        AssertThat(entry.GetProperty("name").GetString()).IsEqual(MainName);
        AssertThat(entry.GetProperty("data").GetString()).IsEqual("kept");
    }

    [TestCase]
    public void ARename_UpdatesTheLabelOnly()
    {
        Write(Main, "kept");
        var renamed = Open(Main with { Name = "Newname" });

        renamed.Save();

        AssertThat(renamed.Data.Text).IsEqual("kept");
        AssertThat(Entry(MainNumber).GetProperty("name").GetString()).IsEqual("Newname");
    }

    [TestCase]
    public void TwoClients_EachKeepTheirOwnCharacter()
    {
        var first = Open(Main);
        var second = Open(Alt);

        first.Data.Text = "main";
        first.Save();
        second.Data.Text = "alt";
        second.Save();
        first.Data.Text = "main again";
        first.Save();

        AssertThat(Open(Main).Data.Text).IsEqual("main again");
        AssertThat(Open(Alt).Data.Text).IsEqual("alt");
    }

    [TestCase]
    public void TwoClients_TheSameCharacter_LastSaveWins()
    {
        var first = Open(Main);
        var second = Open(Main);

        first.Data.Text = "first";
        first.Save();
        second.Data.Text = "second";
        second.Save();

        AssertThat(Open(Main).Data.Text).IsEqual("second");
    }

    [TestCase]
    public void NumberZero_IsNeverSaved()
    {
        var file = Open(new CharacterId(0, ""));
        file.Data.Text = "lost";

        file.Save();

        AssertThat(File.Exists(OwnPath)).IsFalse();
    }

    [TestCase]
    public void DataMadeUnderNumberZero_CarriesOverToTheFirstNumber()
    {
        var character = new CharacterId(0, "");
        var file = new CharacterFile<TestCharacterData>(server, () => character);
        file.Data.Text = "typed early";

        character = new CharacterId(7, "Newchar");
        file.Save();

        AssertThat(file.Data.Text).IsEqual("typed early");
        AssertThat(Open(new CharacterId(7, "Newchar")).Data.Text).IsEqual("typed early");
    }

    [TestCase]
    public void ANumberWithSavedData_LoadsItsOwn()
    {
        Write(new CharacterId(7, "Seven"), "saved");
        var character = new CharacterId(0, "");
        var file = new CharacterFile<TestCharacterData>(server, () => character);
        file.Data.Text = "typed early";

        character = new CharacterId(7, "Seven");

        AssertThat(file.Data.Text).IsEqual("saved");
    }

    [TestCase]
    public void ANewNumber_ReloadsTheData()
    {
        Write(Alt, "alt");
        var character = Main;
        var file = new CharacterFile<TestCharacterData>(server, () => character);
        file.Data.Text = "main";
        file.Save();

        character = Alt;

        AssertThat(file.Data.Text).IsEqual("alt");
    }

    [TestCase]
    public void ABadFile_IsSetAsideAndStartsEmpty()
    {
        File.WriteAllText(OwnPath, "not json {");

        var file = Open(Main);

        AssertThat(file.Data.Text).IsEqual("");
        AssertThat(File.ReadAllText(OwnPath + ".bad")).IsEqual("not json {");
    }

    [TestCase]
    public void NoOwnFile_ImportsEveryCharacter()
    {
        File.WriteAllText(ImportPath, $"{MainNumber}=main\n{AltNumber}=alt\n");

        Open(Main).Save();

        AssertThat(Entry(MainNumber).GetProperty("data").GetString()).IsEqual("main");
        AssertThat(Entry(AltNumber).GetProperty("data").GetString()).IsEqual("alt");
        AssertThat(Entry(AltNumber).GetProperty("name").GetString()).IsEqual("");
        AssertThat(File.ReadAllText(ImportPath)).IsEqual($"{MainNumber}=main\n{AltNumber}=alt\n");
    }

    [TestCase]
    public void AnImportedCharacter_GetsItsNameOnItsNextSave()
    {
        File.WriteAllText(ImportPath, $"{MainNumber}=main\n{AltNumber}=alt\n");
        Open(Main).Save();

        Open(Alt).Save();

        AssertThat(Entry(AltNumber).GetProperty("name").GetString()).IsEqual(AltName);
        AssertThat(Entry(AltNumber).GetProperty("data").GetString()).IsEqual("alt");
    }

    [TestCase]
    public void AnEntryWithoutData_IsSkipped()
    {
        File.WriteAllText(OwnPath, "{\"version\":1,\"characters\":{\"" + AltNumber + "\":{\"name\":\"Altchar\"}}}");
        var file = Open(Main);
        file.Data.Text = "main";

        file.Save();

        AssertThat(Open(Main).Data.Text).IsEqual("main");
        AssertThat(Open(Alt).Data.Text).IsEqual("");
    }

    [TestCase]
    public void ASaveWhileTheFileIsDamaged_KeepsTheOtherCharacters()
    {
        var first = Open(Main);
        Write(Alt, "alt");
        first.Data.Text = "main";
        first.Save();
        File.WriteAllText(OwnPath, "not json {");

        first.Data.Text = "main again";
        first.Save();

        AssertThat(Open(Alt).Data.Text).IsEqual("alt");
        AssertThat(Open(Main).Data.Text).IsEqual("main again");
    }

    [TestCase]
    public void ASaveWhileTheFileIsLocked_WaitsForTheNextSave()
    {
        Write(Alt, "alt");
        var file = Open(Main);
        file.Data.Text = "main";

        using (new FileStream(OwnPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            file.Save();
        }

        AssertThat(file.Data.Changed).IsTrue();
        file.Save();
        AssertThat(Open(Alt).Data.Text).IsEqual("alt");
        AssertThat(Open(Main).Data.Text).IsEqual("main");
    }

    [TestCase]
    public void ALockedImport_TurnsSavingOff()
    {
        File.WriteAllText(ImportPath, $"{MainNumber}=main\n");
        CharacterFile<TestCharacterData> file;
        using (new FileStream(ImportPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            file = Open(Main);
        }

        file.Data.Text = "typed";
        file.Save();

        AssertThat(File.Exists(OwnPath)).IsFalse();
    }

    private CharacterFile<TestCharacterData> Open(CharacterId character) => new(server, () => character);

    private void Write(CharacterId character, string text)
    {
        var file = Open(character);
        file.Data.Text = text;
        file.Save();
    }

    private JsonElement Entry(uint number)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(OwnPath));
        return document.RootElement.GetProperty("characters").GetProperty(number.ToString()).Clone();
    }
}
