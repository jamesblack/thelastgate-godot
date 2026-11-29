using System.Buffers.Binary;
using System.IO.Compression;
using TheLastGate.Notes;

namespace TheLastGate.GodotTests.Notes;

// The client no longer writes the binary notes format; tests make old files with this to check they still import.
public static class OldNoteFile
{
    private const uint CurrentFormat = 3;
    private const int HeaderSize = 16;
    private const byte MinimapFlag = 1;
    private const byte WorldFlag = 2;

    public static byte[] Write(NoteSet set)
    {
        var payload = new List<byte>
        {
            (byte)((set.ShowOnMinimap ? MinimapFlag : 0) | (set.ShowInWorld ? WorldFlag : 0)),
        };
        NoteCodec.EncodeTree(set, 0, payload);
        return Wrap(CurrentFormat, payload.ToArray());
    }

    public static byte[] Wrap(uint format, byte[] payload)
    {
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.SmallestSize, true))
        {
            zlib.Write(payload);
        }

        var file = new byte[HeaderSize + compressed.Length];
        "TLGA"u8.CopyTo(file);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), format);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(8), (uint)payload.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(12), (uint)compressed.Length);
        compressed.ToArray().CopyTo(file, HeaderSize);
        return file;
    }
}
