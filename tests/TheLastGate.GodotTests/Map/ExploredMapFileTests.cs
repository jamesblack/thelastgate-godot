using GdUnit4;
using Godot;
using TheLastGate.Map;
using TheLastGate.Net;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Map;

[TestSuite]
[RequireGodotRuntime]
public sealed class ExploredMapFileTests
{
    private const int Port = 5555;

    private ServerAddress server = null!;

    private string OwnPath =>
        ProjectSettings.GlobalizePath("user://" + ServerFiles.Name("TLGMap_", server.Host, server.Port));

    [BeforeTest]
    public void UseAFreshServer() => server = new ServerAddress($"map-{Guid.NewGuid():N}.invalid", "", Port);

    [AfterTest]
    public void DeleteItsFiles()
    {
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(OwnPath)!, $"*{server.Host}*"))
        {
            File.Delete(file);
        }
    }

    [TestCase]
    public void ToBytesThenFromBytes_KeepsTheTiles()
    {
        var map = ExploredMap.Empty();
        map.SetTile(2, 2, 0x0202);

        var loaded = ExploredMap.FromBytes(map.ToBytes());

        AssertThat(loaded!.ColourAt(2, 2)).IsEqual(0x0202u);
        AssertThat(loaded.Changed).IsFalse();
    }

    [TestCase]
    public void FromBytes_Garbage_IsNull() => AssertThat(ExploredMap.FromBytes("not a map file at all"u8)).IsNull();

    [TestCase]
    public void SavedThroughTheServerFile_LoadsAgain()
    {
        var file = new ServerFile<ExploredMap>(server);
        file.Data.SetTile(1, 1, 0x123456);

        file.Save();

        AssertThat(new ServerFile<ExploredMap>(server).Data.ColourAt(1, 1)).IsEqual(0x123456u);
    }

    [TestCase]
    public void WriteEmpty_LeavesAnEmptyMapOnDisk()
    {
        var file = new ServerFile<ExploredMap>(server);
        file.Data.SetTile(1, 1, 0x123456);
        file.Save();

        AssertThat(ServerFile<ExploredMap>.WriteEmpty(server)).IsTrue();

        AssertThat(new ServerFile<ExploredMap>(server).Data.ColourAt(1, 1)).IsEqual(0u);
        AssertThat(File.Exists(OwnPath)).IsTrue();
    }

    [TestCase]
    public void ItsImport_IsTheSdlClientsMap() =>
        AssertThat(ExploredMap.ImportPaths(server))
            .ContainsExactly(ServerFiles.SdlClientPath("TLGMap_", server.Host, server.Port));
}
