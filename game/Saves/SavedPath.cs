using System;
using System.IO;
using Godot;
using TheLastGate.Net;

namespace TheLastGate.Saves;

public enum SavedRead
{
    Missing,
    Read,
    Unopenable,
}

internal sealed class SavedPath
{
    private const string SetAsideSuffix = ".bad";
    private const string TemporarySuffix = ".tmp";

    public SavedPath(string prefix, ServerAddress server) =>
        FullPath = ProjectSettings.GlobalizePath("user://" + ServerFiles.Name(prefix, server.Host, server.Port));

    public string FullPath { get; }

    public string FileName => Path.GetFileName(FullPath);

    public SavedRead TryRead(out byte[] bytes) => TryRead(FullPath, out bytes);

    public static SavedRead TryRead(string path, out byte[] bytes)
    {
        bytes = [];
        if (!File.Exists(path))
        {
            return SavedRead.Missing;
        }

        try
        {
            bytes = File.ReadAllBytes(path);
            return SavedRead.Read;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Couldn't read {path}, so changes to it won't be saved this session");
            return SavedRead.Unopenable;
        }
    }

    public bool SetAside()
    {
        var candidate = FullPath + SetAsideSuffix;
        for (var attempt = 2; File.Exists(candidate); attempt++)
        {
            candidate = FullPath + SetAsideSuffix + attempt;
        }

        try
        {
            File.Move(FullPath, candidate);
            GD.PushWarning($"{FullPath} couldn't be read and was set aside as {candidate}");
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"{FullPath} couldn't be read or set aside, so changes to it won't be saved this session");
            return false;
        }
    }

    // Written beside the old file and swapped in, so a crash mid-save never leaves half a file.
    public bool Write(byte[] bytes)
    {
        var temporaryPath = FullPath + TemporarySuffix;
        try
        {
            File.WriteAllBytes(temporaryPath, bytes);
            File.Move(temporaryPath, FullPath, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Couldn't save {FullPath}");
            TryDelete(temporaryPath);
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning($"Couldn't remove {path}");
        }
    }
}
