using System;
using Godot;

namespace TheLastGate.Config;

public partial class WindowSizeKeeper : Node
{
    private static readonly Vector2I SmallestSize = new(640, 360);

    private static bool HasOwnWindow => DisplayServer.GetName() != "headless" && !Engine.IsEmbeddedInEditor();

    // Resizing before the first scene is ready makes its full-screen controls resize too early.
    public override void _Ready()
    {
        if (HasOwnWindow)
        {
            Callable.From(Restore).CallDeferred();
        }
    }

    public override void _ExitTree()
    {
        if (!HasOwnWindow)
        {
            return;
        }

        var mode = DisplayServer.WindowGetMode();
        if (mode is not (DisplayServer.WindowMode.Windowed or DisplayServer.WindowMode.Maximized))
        {
            return;
        }

        var settings = ClientSettings.Load();
        settings.WindowMaximized = mode == DisplayServer.WindowMode.Maximized;
        if (!settings.WindowMaximized)
        {
            settings.WindowSize = DisplayServer.WindowGetSize();
        }

        settings.Save();
    }

    public static Vector2I Fit(Vector2I saved, Vector2I available) =>
        new(FitSide(saved.X, SmallestSize.X, available.X), FitSide(saved.Y, SmallestSize.Y, available.Y));

    private static int FitSide(int saved, int smallest, int available) =>
        Math.Min(Math.Max(saved, smallest), available);

    private static void Restore()
    {
        var settings = ClientSettings.Load();
        if (settings.WindowSize is { } saved)
        {
            CentreAtSize(saved);
        }

        if (settings.WindowMaximized && DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Windowed)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Maximized);
        }
    }

    // Sizes and positions here are the client area's, so the title bar and borders are taken off the screen's space.
    private static void CentreAtSize(Vector2I saved)
    {
        var usable = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        var decorations = DisplayServer.WindowGetSizeWithDecorations() - DisplayServer.WindowGetSize();
        var topLeftDecorations = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
        var size = Fit(saved, usable.Size - decorations);
        DisplayServer.WindowSetSize(size);
        DisplayServer.WindowSetPosition(usable.Position + (usable.Size - size - decorations) / 2 + topLeftDecorations);
    }
}
