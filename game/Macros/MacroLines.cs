using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Hotkeys;
using TheLastGate.Net;

namespace TheLastGate.Macros;

public sealed class MacroLines
{
    private readonly Dictionary<string, string[]> byCharacter = [];
    private readonly HashSet<string> changedCharacters = [];

    public bool Changed => changedCharacters.Count > 0;

    public IReadOnlyDictionary<string, IReadOnlyList<string>> Saved =>
        byCharacter
            .Where(character => character.Value.Any(line => line != ""))
            .ToDictionary(character => character.Key, character => (IReadOnlyList<string>)character.Value.ToArray());

    public IReadOnlyList<string> For(string characterName) =>
        byCharacter.TryGetValue(characterName, out var lines) ? lines.ToArray() : EmptyLines();

    public void Set(string characterName, int slot, string text)
    {
        var line = text.Length > ChatPackets.MaxLength ? text[..ChatPackets.MaxLength] : text;
        if (!byCharacter.TryGetValue(characterName, out var lines))
        {
            lines = EmptyLines();
            byCharacter[characterName] = lines;
        }

        if (lines[slot] == line)
        {
            return;
        }

        lines[slot] = line;
        changedCharacters.Add(characterName);
    }

    public void Clear(string characterName)
    {
        byCharacter.Remove(characterName);
        changedCharacters.Add(characterName);
    }

    public void ClearChanged() => changedCharacters.Clear();

    // Another client on the same server may have saved its own characters since this copy was read.
    public MacroLines Over(MacroLines saved)
    {
        var merged = new MacroLines();
        foreach (var (name, lines) in saved.byCharacter)
        {
            merged.byCharacter[name] = lines.ToArray();
        }

        foreach (var name in changedCharacters)
        {
            if (byCharacter.TryGetValue(name, out var lines))
            {
                merged.byCharacter[name] = lines.ToArray();
            }
            else
            {
                merged.byCharacter.Remove(name);
            }
        }

        return merged;
    }

    private static string[] EmptyLines()
    {
        var lines = new string[Bindings.MacroCount];
        Array.Fill(lines, "");
        return lines;
    }
}
