using System;
using System.Collections.Generic;
using TheLastGate.Hotkeys;

namespace TheLastGate.Macros;

public sealed class CharacterMacros(MacroLines lines, Func<string> characterName, Action save)
{
    public IReadOnlyList<string> Lines => lines.For(characterName());

    public void Set(int slot, string text)
    {
        lines.Set(characterName(), slot, text);
        save();
    }

    public void Clear()
    {
        lines.Clear(characterName());
        save();
    }

    public string? LineFor(string bindingId) =>
        Bindings.MacroSlot(bindingId) is { } slot && Lines[slot] is { Length: > 0 } line ? line : null;
}
