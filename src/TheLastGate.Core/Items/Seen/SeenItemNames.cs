using System;
using System.Linq;

namespace TheLastGate.Items.Seen;

public sealed record ItemNameParts(string Prefix, string BaseName, string Suffix);

// The prefixes and suffixes create_special_item in the server's helper.c adds, in its roll order. A legendary item is
// named "<prefix> <suffix>, <base>" from the Latin columns; any other is "<prefix>'s <base> of <suffix>".
public static class SeenItemNames
{
    public const int ServerNameLength = 39;

    public static readonly string[] Prefixes =
        ["Lion's", "Snake's", "Owl's", "Weasel's", "Bear's", "Angelic", "Glowing", "Rabbit's", "Centurion's", "Godly"];

    public static readonly string[] Suffixes =
    [
        "of Braveness", "of Willpower", "of Intuition", "of Agility", "of Strength", "of the Adept", "of Vitality",
        "of Vigor", "of Spirits", "of Offense", "of Defense", "of Resisting", "of Wizardry", "of Battle", "of Nothing",
    ];

    private static readonly string[] LegendaryPrefixes =
        ["Leo", "Anguis", "Ibis", "Mus", "Ursa", "Angelus", "Lux", "Lepus", "Centurio", "Deus"];

    private static readonly string[] LegendarySuffixes =
    [
        "Fortem", "Autem", "Intuitio", "Agilitas", "Viribus", "Callidus", "Vitale", "Vigor", "Spiritus", "Impetus",
        "Defendere", "Perfugium", "Incantator", "Bellum", "Null",
    ];

    public static ItemNameParts Split(string name) => Legendary(name) ?? Special(name);

    public static int PrefixOrder(string prefix) => Order(prefix, Prefixes, LegendaryPrefixes);

    public static int SuffixOrder(string suffix) => Order(suffix, Suffixes, LegendarySuffixes);

    private static ItemNameParts? Legendary(string name)
    {
        var comma = name.IndexOf(", ", StringComparison.Ordinal);
        if (comma < 0)
        {
            return null;
        }

        var words = name[..comma].Split(' ');
        var (prefix, suffix) = words switch
        {
            [var only] => ("", only),
            [var first, var second] => (first, second),
            _ => ("", ""),
        };
        var known = LegendarySuffixes.Contains(suffix) && (prefix.Length == 0 || LegendaryPrefixes.Contains(prefix));
        return known ? new ItemNameParts(prefix, name[(comma + 2)..], suffix) : null;
    }

    private static ItemNameParts Special(string name)
    {
        var prefix = Prefixes.FirstOrDefault(each => name.StartsWith(each + " ", StringComparison.Ordinal)) ?? "";
        var rest = prefix.Length > 0 ? name[(prefix.Length + 1)..] : name;
        var suffix = Suffixes.FirstOrDefault(each => rest.EndsWith(" " + each, StringComparison.Ordinal))
            ?? CutSuffix(name, rest);
        if (suffix.Length == 0)
        {
            return new ItemNameParts(prefix, rest, "");
        }

        var cut = rest.EndsWith(" " + suffix, StringComparison.Ordinal)
            ? suffix.Length + 1
            : rest.Length - rest.LastIndexOf(" of ", StringComparison.Ordinal);
        return new ItemNameParts(prefix, rest[..^cut], suffix);
    }

    // The server keeps 39 characters of a name, so a long one loses the end of its suffix.
    private static string CutSuffix(string name, string rest)
    {
        if (name.Length != ServerNameLength)
        {
            return "";
        }

        var start = rest.LastIndexOf(" of ", StringComparison.Ordinal);
        if (start < 0)
        {
            return "";
        }

        var tail = rest[(start + 1)..];
        return Suffixes.FirstOrDefault(each => each.StartsWith(tail, StringComparison.Ordinal)) ?? "";
    }

    private static int Order(string part, string[] special, string[] legendary)
    {
        var index = Array.IndexOf(special, part);
        if (index < 0)
        {
            index = Array.IndexOf(legendary, part);
        }

        return part.Length == 0 ? -1 : index < 0 ? int.MaxValue : index;
    }
}
