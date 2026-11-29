using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TheLastGate.Hotkeys;

namespace TheLastGate.Macros;

public static class MacroStore
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static string Save(MacroLines lines) =>
        JsonSerializer.Serialize(
            new FileModel(
                CurrentVersion,
                lines.Saved.ToDictionary(
                    character => character.Key,
                    character => (List<string?>?)character.Value.Cast<string?>().ToList())),
            Options);

    public static MacroLines? Load(string json)
    {
        FileModel? file;
        try
        {
            file = JsonSerializer.Deserialize<FileModel>(json, Options);
        }
        catch (JsonException)
        {
            return null;
        }

        if (file is not { Version: CurrentVersion, Characters: { } characters })
        {
            return null;
        }

        var lines = new MacroLines();
        foreach (var (name, saved) in characters)
        {
            foreach (var (line, slot) in (saved ?? []).Take(Bindings.MacroCount).Select((line, slot) => (line, slot)))
            {
                lines.Set(name, slot, line ?? "");
            }
        }

        lines.ClearChanged();
        return lines;
    }

    private sealed record FileModel(int Version, Dictionary<string, List<string?>?>? Characters);
}
