using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Items.Seen;
using TheLastGate.Saves;

namespace TheLastGate.Items;

public sealed class SeenItems(SeenItemLog log) : IServerData<SeenItems>
{
    private const int FileVersion = 1;

    public SeenItemLog Log { get; } = log;
    public static string FilePrefix => "TLGSeenItems_";

    public bool Changed => Log.Changed;

    public static SeenItems Empty() => new(new SeenItemLog());

    public static SeenItems? FromBytes(ReadOnlySpan<byte> bytes) =>
        JsonSave.Read<FileModel>(bytes, FileVersion) is { Items: { } items } && items.All(IsWhole)
            ? new SeenItems(new SeenItemLog(items))
            : null;

    public void ClearChanged() => Log.ClearChanged();

    public byte[] ToBytes() => JsonSave.Write(FileVersion, new FileModel(Log.Items));

    // System.Text.Json leaves a missing or null member null whatever its declared type, and a record missing one
    // would only fail later, in the middle of the game.
    private static bool IsWhole(SeenItem? item) =>
        item is
        {
            Key: not null,
            Name: not null,
            Description: not null,
            Stats: not null,
            Effects: not null,
            OtherLines: not null,
            CanBe: not null,
            Blessings: not null,
        }
        && item.Stats.All(stat => stat is { Name: not null, Kind: not null, RankName: not null })
        && new[] { item.Effects, item.OtherLines, item.CanBe, item.Blessings }.All(texts =>
            texts.All(text => text != null));

    private sealed record FileModel(IReadOnlyList<SeenItem>? Items);
}
