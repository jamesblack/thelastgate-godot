using GdUnit4;
using TheLastGate.Net;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Saves;

[TestSuite]
[RequireGodotRuntime]
public class ServerFileTests
{
    private const int Port = 5555;

    private ServerAddress server = null!;

    private string OwnPath => TestServerData.PathOf(TestServerData.Prefix, server);

    private string FirstImportPath => TestServerData.PathOf(TestServerData.FirstImportPrefix, server);

    private string SecondImportPath => TestServerData.PathOf(TestServerData.SecondImportPrefix, server);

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
    public void NoFile_StartsEmpty_AndUnchanged()
    {
        var file = new ServerFile<TestServerData>(server);

        AssertThat(file.Data.Text).IsEqual("");
        AssertThat(file.Data.Changed).IsFalse();
        AssertThat(file.WasSetAside).IsFalse();
    }

    [TestCase]
    public void SaveThenOpenAgain_KeepsTheData()
    {
        var file = new ServerFile<TestServerData>(server);
        file.Data.Text = "kept";

        file.Save();

        AssertThat(file.Data.Changed).IsFalse();
        AssertThat(new ServerFile<TestServerData>(server).Data.Text).IsEqual("kept");
        AssertThat(file.FileName).IsEqual(Path.GetFileName(OwnPath));
    }

    [TestCase]
    public void Save_WhenUnchanged_WritesNothing()
    {
        new ServerFile<TestServerData>(server).Save();

        AssertThat(File.Exists(OwnPath)).IsFalse();
    }

    [TestCase]
    public void Save_LeavesNoTemporaryFile()
    {
        var file = new ServerFile<TestServerData>(server);
        file.Data.Text = "kept";

        file.Save();

        AssertThat(File.Exists(OwnPath + ".tmp")).IsFalse();
    }

    [TestCase]
    public void ABadFile_IsSetAsideAndStartsEmpty()
    {
        File.WriteAllText(OwnPath, TestServerData.Unreadable);

        var file = new ServerFile<TestServerData>(server);

        AssertThat(file.WasSetAside).IsTrue();
        AssertThat(file.Data.Text).IsEqual("");
        AssertThat(File.Exists(OwnPath)).IsFalse();
        AssertThat(File.ReadAllText(OwnPath + ".bad")).IsEqual(TestServerData.Unreadable);
    }

    [TestCase]
    public void ASecondBadFile_IsSetAsideAsBad2()
    {
        File.WriteAllText(OwnPath + ".bad", "older");
        File.WriteAllText(OwnPath, TestServerData.Unreadable);

        _ = new ServerFile<TestServerData>(server);

        AssertThat(File.ReadAllText(OwnPath + ".bad")).IsEqual("older");
        AssertThat(File.ReadAllText(OwnPath + ".bad2")).IsEqual(TestServerData.Unreadable);
    }

    [TestCase]
    public void ABadFile_DoesNotTryTheImports()
    {
        File.WriteAllText(OwnPath, TestServerData.Unreadable);
        File.WriteAllText(FirstImportPath, "old");

        var file = new ServerFile<TestServerData>(server);

        AssertThat(file.Data.Text).IsEqual("");
    }

    [TestCase]
    public void NoOwnFile_ImportsTheFirstPathThatExists()
    {
        File.WriteAllText(SecondImportPath, "second");

        var file = new ServerFile<TestServerData>(server);
        file.Save();

        AssertThat(file.Data.Text).IsEqual("second");
        AssertThat(File.ReadAllText(OwnPath)).IsEqual("second");
    }

    [TestCase]
    public void AnUnreadableImport_StopsThereAndStartsEmpty()
    {
        File.WriteAllText(FirstImportPath, TestServerData.Unreadable);
        File.WriteAllText(SecondImportPath, "second");

        var file = new ServerFile<TestServerData>(server);

        AssertThat(file.Data.Text).IsEqual("");
        AssertThat(File.ReadAllText(FirstImportPath)).IsEqual(TestServerData.Unreadable);
    }

    [TestCase]
    public void ALockedImport_TurnsSavingOff()
    {
        File.WriteAllText(FirstImportPath, "old");
        ServerFile<TestServerData> file;
        using (new FileStream(FirstImportPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            file = new ServerFile<TestServerData>(server);
        }

        file.Data.Text = "typed";
        file.Save();

        AssertThat(File.Exists(OwnPath)).IsFalse();
    }

    [TestCase]
    public void ABadFileThatCantBeSetAside_TurnsSavingOff()
    {
        File.WriteAllText(OwnPath, TestServerData.Unreadable);
        ServerFile<TestServerData> file;
        using (new FileStream(OwnPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            file = new ServerFile<TestServerData>(server);
        }

        file.Data.Text = "typed";
        file.Save();

        AssertThat(file.WasSetAside).IsFalse();
        AssertThat(File.ReadAllText(OwnPath)).IsEqual(TestServerData.Unreadable);
    }

    [TestCase]
    public void AnImport_LeavesTheOldFileAlone()
    {
        File.WriteAllText(FirstImportPath, "old");
        var file = new ServerFile<TestServerData>(server);

        file.Save();

        AssertThat(File.ReadAllText(FirstImportPath)).IsEqual("old");
        AssertThat(File.ReadAllText(OwnPath)).IsEqual("old");
    }

    [TestCase]
    public void Save_WhenTheWriteFails_StaysChanged()
    {
        File.WriteAllText(OwnPath, "before");
        var file = new ServerFile<TestServerData>(server);
        file.Data.Text = "after";

        using (new FileStream(OwnPath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            file.Save();
        }

        AssertThat(file.Data.Changed).IsTrue();
        file.Save();
        AssertThat(File.ReadAllText(OwnPath)).IsEqual("after");
    }

    [TestCase]
    public void WriteEmpty_ReplacesTheFileWithEmptyData()
    {
        File.WriteAllText(OwnPath, "full");

        AssertThat(ServerFile<TestServerData>.WriteEmpty(server)).IsTrue();

        AssertThat(new ServerFile<TestServerData>(server).Data.Text).IsEqual("");
    }
}
