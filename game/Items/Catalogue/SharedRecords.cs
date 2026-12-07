using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Saves;

namespace TheLastGate.Items.Catalogue;

public sealed class SharedRecords(Dictionary<string, string> fingerprints) : IServerData<SharedRecords>
{
    private const int FileVersion = 1;

    public static string FilePrefix => "TLGSharedItems_";

    public bool Changed { get; private set; }

    public static SharedRecords Empty() => new([]);

    public static SharedRecords? FromBytes(ReadOnlySpan<byte> bytes) =>
        JsonSave.Read<FileModel>(bytes, FileVersion) is { Fingerprints: { } read }
        && read.All(pair => pair.Key != null && pair.Value != null)
            ? new SharedRecords(new Dictionary<string, string>(read))
            : null;

    public void ClearChanged() => Changed = false;

    public byte[] ToBytes() => JsonSave.Write(FileVersion, new FileModel(fingerprints));

    public string? Fingerprint(string key) => fingerprints.GetValueOrDefault(key);

    public void Remember(string key, string fingerprint)
    {
        if (fingerprints.GetValueOrDefault(key) != fingerprint)
        {
            fingerprints[key] = fingerprint;
            Changed = true;
        }
    }

    private sealed record FileModel(IReadOnlyDictionary<string, string>? Fingerprints);
}
