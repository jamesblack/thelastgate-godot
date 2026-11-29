using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TheLastGate.Hotkeys;
using TheLastGate.Net;
using TheLastGate.Saves;

namespace TheLastGate.Macros;

public sealed class MacroLines : ICharacterData<MacroLines>
{
    private readonly string[] lines = Enumerable.Repeat("", Bindings.MacroCount).ToArray();

    public IReadOnlyList<string> Lines => lines;

    public static string FilePrefix => "TLGMacros_";

    public bool Changed { get; private set; }

    public static MacroLines Empty() => new();

    public static MacroLines FromJson(JsonElement saved)
    {
        var macros = new MacroLines();
        if (saved.ValueKind != JsonValueKind.Array)
        {
            return macros;
        }

        foreach (var (line, slot) in saved.EnumerateArray()
            .Take(Bindings.MacroCount)
            .Select((line, slot) => (line, slot)))
        {
            macros.Set(slot, line.ValueKind == JsonValueKind.String ? line.GetString()! : "");
        }

        macros.ClearChanged();
        return macros;
    }

    public void ClearChanged() => Changed = false;

    public JsonElement ToJson() => JsonSerializer.SerializeToElement(lines);

    public void Set(int slot, string text)
    {
        var line = text.Length > ChatPackets.MaxLength ? text[..ChatPackets.MaxLength] : text;
        if (lines[slot] == line)
        {
            return;
        }

        lines[slot] = line;
        Changed = true;
    }

    public void Clear()
    {
        Array.Fill(lines, "");
        Changed = true;
    }

    public string? LineFor(string bindingId) =>
        Bindings.MacroSlot(bindingId) is { } slot && lines[slot] is { Length: > 0 } line ? line : null;
}
