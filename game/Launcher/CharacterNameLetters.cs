using System.Linq;

namespace TheLastGate.Launcher;

public static class CharacterNameLetters
{
    // Matches the server's isalpha check on a new name in the C locale.
    public static bool IsAllowed(char letter) => letter is >= 'A' and <= 'Z' or >= 'a' and <= 'z';

    public static string Keep(string name) => string.Concat(name.Where(IsAllowed));
}
