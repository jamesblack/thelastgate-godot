using GdUnit4;
using Godot;
using TheLastGate.Net;
using TheLastGate.Notes;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Notes;

[TestSuite]
[RequireGodotRuntime]
public sealed class NoteFileTests
{
    private const int Port = 5555;

    private ServerAddress server = null!;

    private string OldOwnPath => UserPath("TLGAnnotations_");

    private string NewPath => UserPath("TLGNotes_");

    [BeforeTest]
    public void UseAFreshServer() => server = new ServerAddress($"notes-{Guid.NewGuid():N}.invalid", "", Port);

    [AfterTest]
    public void DeleteItsFiles()
    {
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(NewPath)!, $"*{server.Host}*"))
        {
            File.Delete(file);
        }
    }

    [TestCase]
    public void ANewNotesFile_ImportsTheOldBinaryNotesAndLeavesThemAlone()
    {
        var old = new NoteSet();
        var keys = old.AddCategory("Keys", 2);
        old.AddPoint(keys, NoteKind.Pin, 100, 200, "Red key");
        var oldBytes = OldNoteFile.Write(old);
        File.WriteAllBytes(OldOwnPath, oldBytes);

        var file = new ServerFile<NoteSet>(server);
        file.Save();

        AssertThat(file.Data.Tree()[0].Notes[0].Label).IsEqual("Red key");
        AssertThat(File.ReadAllBytes(OldOwnPath)).IsEqual(oldBytes);
        AssertThat(new ServerFile<NoteSet>(server).Data.Tree()[0].Name).IsEqual("Keys");
        AssertThat(File.Exists(NewPath)).IsTrue();
    }

    [TestCase]
    public void TheOwnOldFile_IsPreferredToTheSdlClients() =>
        AssertThat(NoteSet.ImportPaths(server))
            .ContainsExactly(OldOwnPath, ServerFiles.SdlClientPath("TLGAnnotations_", server.Host, server.Port));

    [TestCase]
    public void NothingToLoad_StartsWithTheFirstCategory() =>
        AssertThat(new ServerFile<NoteSet>(server).Data.Categories.Select(category => category.Name))
            .ContainsExactly("My notes");

    private string UserPath(string prefix) =>
        ProjectSettings.GlobalizePath("user://" + ServerFiles.Name(prefix, server.Host, server.Port));
}
