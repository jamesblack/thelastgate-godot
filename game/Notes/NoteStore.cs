using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace TheLastGate.Notes;

// The notes' old binary file, read once to import it; the client now keeps its notes as JSON.
// "TLGA", then little-endian u32 format, payload size and compressed size, then the zlib-compressed payload: a
// show-on-minimap byte and the category tree. Formats 1 and 2 hold a varint category count and for each a visible
// byte, a show-labels byte (format 2 only) and the category body without note colours.
public static class NoteStore
{
    private const uint FirstFormat = 1;
    private const uint NewestFormat = 3;
    private const uint FirstTreeFormat = 3;
    private const uint FirstLabelsFormat = 2;
    private const int HeaderSize = 16;
    private const int LargestPayload = 16 * 1024 * 1024;
    private const byte MinimapFlag = 1;
    private const byte WorldFlag = 2;

    private static ReadOnlySpan<byte> Magic => "TLGA"u8;

    public static NoteSet? Load(ReadOnlySpan<byte> file)
    {
        if (file.Length < HeaderSize || !file[..Magic.Length].SequenceEqual(Magic))
        {
            return null;
        }

        var format = BinaryPrimitives.ReadUInt32LittleEndian(file[4..]);
        var payloadSize = BinaryPrimitives.ReadUInt32LittleEndian(file[8..]);
        var compressedSize = BinaryPrimitives.ReadUInt32LittleEndian(file[12..]);
        if (format is < FirstFormat or > NewestFormat
            || payloadSize is 0 or > LargestPayload
            || compressedSize == 0
            || compressedSize > CompressBound(payloadSize)
            || compressedSize > file.Length - HeaderSize)
        {
            return null;
        }

        if (Inflate(file.Slice(HeaderSize, (int)compressedSize), (int)payloadSize) is not { } payload)
        {
            return null;
        }

        var set = format >= FirstTreeFormat ? ParseTree(payload) : ParseLegacy(payload, format);
        if (set != null)
        {
            set.Changed = false;
        }

        return set;
    }

    // zlib's own bound on how big compressing a payload can make it.
    private static long CompressBound(uint size) => size + (size >> 12) + (size >> 14) + (size >> 25) + 13;

    private static byte[]? Inflate(ReadOnlySpan<byte> compressed, int expectedSize)
    {
        try
        {
            using var zlib = new ZLibStream(new MemoryStream(compressed.ToArray()), CompressionMode.Decompress);
            var payload = new byte[expectedSize];
            zlib.ReadExactly(payload);
            return zlib.ReadByte() == -1 ? payload : null;
        }
        catch (Exception exception) when (exception is EndOfStreamException or InvalidDataException)
        {
            return null;
        }
    }

    private static NoteSet? ParseTree(byte[] payload)
    {
        var offset = 1;
        if (NoteCodec.DecodeTree(payload, ref offset, false, out var tree) != NoteDecodeResult.Decoded
            || offset != payload.Length)
        {
            return null;
        }

        tree!.ShowOnMinimap = (payload[0] & MinimapFlag) != 0;
        tree.ShowInWorld = (payload[0] & WorldFlag) != 0;
        return tree;
    }

    private static NoteSet? ParseLegacy(byte[] payload, uint format)
    {
        var set = new NoteSet { ShowOnMinimap = payload[0] != 0 };
        var offset = 1;
        if (!NoteCodec.TryReadVarint(payload, ref offset, out var categoryCount)
            || categoryCount > NoteLimits.Categories)
        {
            return null;
        }

        for (var index = 0; index < categoryCount; index++)
        {
            var flagsSize = format >= FirstLabelsFormat ? 2 : 1;
            if (payload.Length - offset < flagsSize)
            {
                return null;
            }

            var visible = payload[offset] != 0;
            var showLabels = format < FirstLabelsFormat || payload[offset + 1] != 0;
            offset += flagsSize;
            if (NoteCodec.DecodeCategory(payload, ref offset, out var category) != NoteDecodeResult.Decoded)
            {
                return null;
            }

            category!.Visible = visible;
            category.ShowLabels = showLabels;
            if (set.Attach(category, 0) == 0)
            {
                return null;
            }
        }

        return offset == payload.Length ? set : null;
    }
}
