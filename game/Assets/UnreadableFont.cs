using System.IO;
using Godot;
using TheLastGate.Config;

namespace TheLastGate.Assets;

public static class UnreadableFont
{
    public const int Size = 7;

    private const string StrayFolder = "stray";
    private const string StrayFile = "stray.ttf";
    public static readonly Color BloodRed = new(0.7f, 0.02f, 0.02f);

    private static GameFont? stray;
    private static bool loaded;

    // Stray's licence forbids changing the file, so its line spacing is trimmed when drawn instead: a run of it never
    // makes a line taller than the font around it.
    public static GameFont For(GameFont lineFont)
    {
        if (!loaded)
        {
            loaded = true;
            stray = Load(Path.Combine(DataPaths.Root(), DataLayout.Fonts, StrayFolder, StrayFile));
        }

        return stray ?? lineFont with { Tint = BloodRed };
    }

    public static GameFont? Load(string path)
    {
        var file = new FontFile();
        if (!File.Exists(path) || file.LoadDynamicFont(path) != Error.Ok)
        {
            GD.PushWarning(
                $"Unreadable characters are drawn in the line's own font, because {path} couldn't be loaded.");
            return null;
        }

        file.GenerateMipmaps = false;
        file.Antialiasing = TextServer.FontAntialiasing.None;
        file.Hinting = TextServer.Hinting.None;
        file.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
        file.AllowSystemFallback = false;

        var trimmed = new FontVariation { BaseFont = file };
        trimmed.SetSpacing(TextServer.SpacingType.Top, -Mathf.CeilToInt(file.GetAscent(Size)));
        trimmed.SetSpacing(TextServer.SpacingType.Bottom, -Mathf.CeilToInt(file.GetDescent(Size)));
        return new GameFont(trimmed, Size, BloodRed);
    }
}
