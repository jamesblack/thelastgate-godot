using System;
using System.Linq;
using TheLastGate.World;

namespace TheLastGate.Hotkeys;

public readonly record struct KeyChord(string Key, MapKeys Modifiers)
{
    private static readonly (MapKeys Modifier, string Long, string Short)[] Prefixes =
    [
        (MapKeys.Shift, "Shift+", "S-"),
        (MapKeys.Ctrl, "Ctrl+", "C-"),
        (MapKeys.Alt, "Alt+", "A-"),
    ];

    private static readonly (MapKeys Key, string Name)[] ModifierKeys =
    [
        (MapKeys.Shift, KeyNames.Shift),
        (MapKeys.Ctrl, KeyNames.Ctrl),
        (MapKeys.Alt, KeyNames.Alt),
    ];

    public string LongName => Prefixed(prefix => prefix.Long);

    // The hotbar's label: "C-1".
    public string ShortName => Prefixed(prefix => prefix.Short);

    // A chord of modifiers alone is held under the last one in display order, so "Shift+Ctrl+Alt" reads as pressed.
    public static KeyChord OfModifiers(MapKeys modifiers)
    {
        var (key, name) = ModifierKeys.Last(modifier => modifiers.HasFlag(modifier.Key));
        return new KeyChord(name, modifiers & ~key);
    }

    // Reads only what LongName writes: modifiers in Shift, Ctrl, Alt order, then a known key.
    public static KeyChord? Parse(string text)
    {
        var modifiers = MapKeys.None;
        var rest = text;
        foreach (var (modifier, prefix, _) in Prefixes)
        {
            if (rest.StartsWith(prefix, StringComparison.Ordinal))
            {
                modifiers |= modifier;
                rest = rest[prefix.Length..];
            }
        }

        return KeyNames.IsValid(rest) ? new KeyChord(rest, modifiers) : null;
    }

    private string Prefixed(Func<(MapKeys Modifier, string Long, string Short), string> name)
    {
        var text = "";
        foreach (var prefix in Prefixes)
        {
            if (Modifiers.HasFlag(prefix.Modifier))
            {
                text += name(prefix);
            }
        }

        return text + Key;
    }
}
