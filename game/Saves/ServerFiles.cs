using System.Linq;

namespace TheLastGate.Saves;

// One file per server, shared by every character, named the way the current client names it so its files can be
// found and read.
public static class ServerFiles
{
    public static string Name(string prefix, string host, int port)
    {
        var safeHost = new string(host.Select(character => IsSafe(character) ? character : '_').ToArray());
        return $"{prefix}{safeHost}_{port}.dat";
    }

    public static string SdlClientPath(string prefix, string host, int port) =>
        SdlClientFolder.FilePath(Name(prefix, host, port));

    private static bool IsSafe(char character) =>
        char.IsAsciiLetterOrDigit(character) || character is '.' or '-' or '_';
}
