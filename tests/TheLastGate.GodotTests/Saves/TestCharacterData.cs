using System.Globalization;
using System.Text;
using System.Text.Json;
using Godot;
using TheLastGate.Net;
using TheLastGate.Saves;

namespace TheLastGate.GodotTests.Saves;

public sealed class TestCharacterData : ICharacterData<TestCharacterData>, ICharacterImport<TestCharacterData>
{
    public const string Prefix = "TLGSavesCharacterTest_";
    public const string ImportPrefix = "TLGSavesCharacterTestOld_";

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

    public static string FilePrefix => Prefix;

    public bool Changed { get; private set; }

    public static TestCharacterData Empty() => new();

    public static TestCharacterData FromJson(JsonElement saved) =>
        new() { text = saved.ValueKind == JsonValueKind.String ? saved.GetString()! : "" };

    public void ClearChanged() => Changed = false;

    public JsonElement ToJson() => JsonSerializer.SerializeToElement(text);

    // The old test format is one "number=text" line per character.
    public static IReadOnlyDictionary<uint, TestCharacterData> ImportAll(ReadOnlySpan<byte> bytes) =>
        Encoding.UTF8.GetString(bytes)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split('=', 2))
            .ToDictionary(
                parts => uint.Parse(parts[0], CultureInfo.InvariantCulture),
                parts => new TestCharacterData { text = parts[1] });

    public static IReadOnlyList<string> ImportPaths(ServerAddress server) => [PathOf(ImportPrefix, server)];

    public static string PathOf(string prefix, ServerAddress server) =>
        ProjectSettings.GlobalizePath("user://" + ServerFiles.Name(prefix, server.Host, server.Port));
}
