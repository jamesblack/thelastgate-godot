using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using TheLastGate.Net;

namespace TheLastGate.Saves;

public sealed class CharacterFile<T> where T : class, ICharacterData<T>
{
    private const int CurrentVersion = 1;
    private const uint NotCreatedYet = 0;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly MethodInfo ImportMethod =
        typeof(CharacterFileImports).GetMethod(nameof(CharacterFileImports.ImportAll))!;

    private readonly Func<CharacterId> character;
    private readonly SavedPath path;
    private readonly bool unopenable;
    private T data = T.Empty();
    private Dictionary<uint, Entry>? imported;
    private Dictionary<uint, Entry> lastEntries = [];
    private uint loadedFor;
    private bool needsSave;
    private string savedName = "";

    public CharacterFile(ServerAddress server, Func<CharacterId> character)
    {
        this.character = character;
        path = new SavedPath(T.FilePrefix, server);
        switch (path.TryRead(out var bytes))
        {
            case SavedRead.Missing:
                (imported, unopenable) = Imported(server);
                break;
            case SavedRead.Unopenable:
                unopenable = true;
                break;
            case SavedRead.Read:
                if (Parse(bytes) == null)
                {
                    unopenable = !path.SetAside();
                }

                break;
            default:
                throw new UnreachableException();
        }

        Load(character());
    }

    public T Data
    {
        get
        {
            var current = character();
            if (current.Number != loadedFor)
            {
                Load(current);
            }

            return data;
        }
    }

    public void Save()
    {
        var current = character();
        var saving = Data;
        if (unopenable || current.Number == NotCreatedYet)
        {
            return;
        }

        if (!saving.Changed && !needsSave && imported == null && savedName == current.Name)
        {
            return;
        }

        if (Entries() is not { } entries)
        {
            return;
        }

        entries[current.Number] = new Entry(current.Name, saving.ToJson());
        if (!path.Write(Serialize(entries)))
        {
            return;
        }

        saving.ClearChanged();
        needsSave = false;
        imported = null;
        savedName = current.Name;
    }

    // Data made before the server gives a new character its number moves to that number, so nothing typed is lost.
    private void Load(CharacterId current)
    {
        var entries = Entries() ?? lastEntries;
        var carriesOver = loadedFor == NotCreatedYet
            && current.Number != NotCreatedYet
            && !entries.ContainsKey(current.Number);
        if (carriesOver)
        {
            needsSave = true;
            savedName = current.Name;
        }
        else if (entries.TryGetValue(current.Number, out var entry))
        {
            data = T.FromJson(entry.Data);
            savedName = entry.Name ?? "";
        }
        else
        {
            data = T.Empty();
            savedName = current.Name;
        }

        loadedFor = current.Number;
    }

    // Null while the file can't be opened. One that won't parse falls back to the entries last read, so a save never
    // drops the other characters.
    private Dictionary<uint, Entry>? Entries()
    {
        Dictionary<uint, Entry> entries;
        switch (path.TryRead(out var bytes))
        {
            case SavedRead.Missing:
                entries = [];
                break;
            case SavedRead.Unopenable:
                return null;
            case SavedRead.Read:
                entries = Parse(bytes) ?? new Dictionary<uint, Entry>(lastEntries);
                break;
            default:
                throw new UnreachableException();
        }

        foreach (var (number, entry) in imported ?? [])
        {
            entries.TryAdd(number, entry);
        }

        lastEntries = new Dictionary<uint, Entry>(entries);
        return entries;
    }

    private static Dictionary<uint, Entry>? Parse(ReadOnlySpan<byte> bytes)
    {
        FileModel? file;
        try
        {
            file = JsonSerializer.Deserialize<FileModel>(bytes, Options);
        }
        catch (JsonException)
        {
            return null;
        }

        if (file is not { Version: CurrentVersion, Characters: { } characters })
        {
            return null;
        }

        var entries = new Dictionary<uint, Entry>();
        foreach (var (key, entry) in characters)
        {
            if (entry is { Data.ValueKind: not JsonValueKind.Undefined }
                && uint.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
            {
                entries[number] = entry with { Name = entry.Name ?? "" };
            }
        }

        return entries;
    }

    private static byte[] Serialize(Dictionary<uint, Entry> entries) =>
        JsonSerializer.SerializeToUtf8Bytes(
            new FileModel(
                CurrentVersion,
                entries.ToDictionary(
                    entry => entry.Key.ToString(CultureInfo.InvariantCulture),
                    entry => (Entry?)entry.Value)),
            Options);

    // T's import members are static, so they are reached through a method that can name both interfaces.
    private static (Dictionary<uint, Entry>? Entries, bool Unopenable) Imported(ServerAddress server)
    {
        if (!typeof(T).GetInterfaces()
            .Any(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICharacterImport<>)))
        {
            return (null, false);
        }

        var (all, unopenable) = ((IReadOnlyDictionary<uint, T>? All, bool Unopenable))ImportMethod
            .MakeGenericMethod(typeof(T))
            .Invoke(null, [server])!;
        return (all?.ToDictionary(pair => pair.Key, pair => new Entry("", pair.Value.ToJson())), unopenable);
    }

    private sealed record Entry(string? Name, JsonElement Data);

    private sealed record FileModel(int Version, Dictionary<string, Entry?>? Characters);
}

internal static class CharacterFileImports
{
    // Only the first old file that exists is tried; one that can't be opened turns saving off, so the import is tried
    // again next time instead of lost.
    public static (IReadOnlyDictionary<uint, TData>? All, bool Unopenable) ImportAll<TData>(ServerAddress server)
        where TData : class, ICharacterData<TData>, ICharacterImport<TData>
    {
        foreach (var importPath in TData.ImportPaths(server))
        {
            switch (SavedPath.TryRead(importPath, out var bytes))
            {
                case SavedRead.Missing:
                    continue;
                case SavedRead.Unopenable:
                    return (null, true);
                case SavedRead.Read:
                    return (TData.ImportAll(bytes), false);
                default:
                    throw new UnreachableException();
            }
        }

        return (null, false);
    }
}
