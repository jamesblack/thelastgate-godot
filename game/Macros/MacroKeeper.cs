using System;
using System.IO;
using Godot;
using TheLastGate.Map;
using TheLastGate.Net;

namespace TheLastGate.Macros;

public sealed class MacroKeeper
{
    private const string FilePrefix = "TLGMacros_";
    private const string SetAsideSuffix = ".bad";
    private const string TemporarySuffix = ".tmp";

    private readonly string path;
    private bool unreadable;

    public MacroKeeper(ServerAddress server)
    {
        path = ProjectSettings.GlobalizePath("user://" + ServerFiles.Name(FilePrefix, server.Host, server.Port));
        Lines = Read() ?? new MacroLines();
    }

    public MacroLines Lines { get; }

    public void Save()
    {
        if (unreadable || !Lines.Changed)
        {
            return;
        }

        var temporaryPath = path + TemporarySuffix;
        try
        {
            File.WriteAllText(temporaryPath, MacroStore.Save(Lines.Over(Saved())));
            File.Move(temporaryPath, path, true);
            Lines.ClearChanged();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Couldn't save the macros to {path}");
        }
    }

    private MacroLines Saved() =>
        File.Exists(path) ? MacroStore.Load(File.ReadAllText(path)) ?? new MacroLines() : new MacroLines();

    private MacroLines? Read()
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(path);
            if (MacroStore.Load(json) is { } lines)
            {
                return lines;
            }

            var setAsidePath = FreeSetAsidePath();
            File.Move(path, setAsidePath);
            GD.PushWarning($"The saved macros couldn't be read and were set aside as {setAsidePath}");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            unreadable = true;
            GD.PushWarning($"Couldn't read the macros from {path}, so changes won't be saved this session");
        }

        return null;
    }

    private string FreeSetAsidePath()
    {
        var candidate = path + SetAsideSuffix;
        for (var attempt = 2; File.Exists(candidate); attempt++)
        {
            candidate = path + SetAsideSuffix + attempt;
        }

        return candidate;
    }
}
