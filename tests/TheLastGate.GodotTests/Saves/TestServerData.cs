using System.Text;
using Godot;
using TheLastGate.Net;
using TheLastGate.Saves;

namespace TheLastGate.GodotTests.Saves;

public sealed class TestServerData : IServerData<TestServerData>, IImportedData<TestServerData>
{
    public const string Prefix = "TLGSavesTest_";
    public const string FirstImportPrefix = "TLGSavesTestOldFirst_";
    public const string SecondImportPrefix = "TLGSavesTestOldSecond_";
    public const string Unreadable = "BAD";

    private string text = "";

    public string Text
    {
        get => text;
        set
        {
            text = value;
            Changed = true;
        }
    }

    public static IReadOnlyList<string> ImportPaths(ServerAddress server) =>
        [PathOf(FirstImportPrefix, server), PathOf(SecondImportPrefix, server)];

    public static TestServerData? Import(ReadOnlySpan<byte> bytes) => FromBytes(bytes);

    public static string FilePrefix => Prefix;

    public bool Changed { get; private set; }

    public static TestServerData Empty() => new();

    public static TestServerData? FromBytes(ReadOnlySpan<byte> bytes)
    {
        var read = Encoding.UTF8.GetString(bytes);
        return read.StartsWith(Unreadable, StringComparison.Ordinal) ? null : new TestServerData { text = read };
    }

    public void ClearChanged() => Changed = false;

    public byte[] ToBytes() => Encoding.UTF8.GetBytes(text);

    public static string PathOf(string prefix, ServerAddress server) =>
        ProjectSettings.GlobalizePath("user://" + ServerFiles.Name(prefix, server.Host, server.Port));
}
