using System.Buffers.Binary;
using TheLastGate.Planner;

namespace TheLastGate.GodotTests.Planner;

// The client no longer writes TLGPlanner.dat; tests make old files with this to check they still import. Format 4:
// a format word and a record count, then 80-byte records.
public static class OldPlannerFile
{
    private const uint Format = 4;
    private const int HeaderSize = 8;
    private const int RecordSize = 80;
    private const int NotPicked = -1;

    public static byte[] Write(IReadOnlyDictionary<uint, PlannerChoices> characters)
    {
        var file = new byte[HeaderSize + characters.Count * RecordSize];
        BinaryPrimitives.WriteUInt32LittleEndian(file, Format);
        BinaryPrimitives.WriteUInt32LittleEndian(file.AsSpan(4), (uint)characters.Count);
        var index = 0;
        foreach (var (character, choices) in characters)
        {
            WriteRecord(file.AsSpan(HeaderSize + index * RecordSize, RecordSize), character, choices);
            index++;
        }

        return file;
    }

    private static void WriteRecord(Span<byte> bytes, uint character, PlannerChoices choices)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, character);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[4..], choices.Weapon is { } weapon ? (int)weapon : NotPicked);
        BinaryPrimitives.WriteInt32LittleEndian(bytes[8..], choices.Offhand is { } offhand ? (int)offhand : NotPicked);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[12..], choices.SpellToggles);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[16..], (uint)choices.TarotCards);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[20..], (uint)(choices.TarotCards >> 32));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes[24..], choices.CorruptorTicks);
        for (var corruptor = 0; corruptor < choices.CorruptorCounts.Length; corruptor++)
        {
            bytes[28 + corruptor] = (byte)Math.Clamp(choices.CorruptorCounts[corruptor], 0, byte.MaxValue);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(bytes[56..], choices.EnchantTicks);
        for (var enchant = 0; enchant < choices.EnchantCounts.Length; enchant++)
        {
            bytes[60 + enchant] = (byte)Math.Clamp(choices.EnchantCounts[enchant], 0, byte.MaxValue);
        }

        BinaryPrimitives.WriteUInt32LittleEndian(bytes[76..], choices.GearTicks);
    }
}
