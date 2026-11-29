using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text.Json;
using Godot;
using TheLastGate.Buffs;
using TheLastGate.Net;
using TheLastGate.Rules;
using TheLastGate.Saves;

namespace TheLastGate.Planner;

// The planner's picks for one character. A weapon or off-hand not picked yet follows the character's best skill.
public sealed class PlannerChoices : ICharacterData<PlannerChoices>, ICharacterImport<PlannerChoices>
{
    private const string OldFileName = "TLGPlanner.dat";

    public const int MostCopies = 20;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private string savedJson;

    public PlannerChoices() => savedJson = Snapshot();

    public CombatWeapon? Weapon { get; set; }

    public CombatOffhand? Offhand { get; set; }

    // Bit 1 << BuffKind is set when that spell is shown buffed.
    public uint SpellToggles { get; set; }

    public ulong TarotCards { get; set; }

    public uint CorruptorTicks { get; set; }

    // Kept while unticked.
    public int[] CorruptorCounts { get; } = new int[TreeEffects.CorruptorCount];

    public uint EnchantTicks { get; set; }

    public int[] EnchantCounts { get; } = new int[ItemEffects.EnchantCount];

    public uint GearTicks { get; set; }

    public static string FilePrefix => "TLGPlannerChoices_";

    public bool Changed => Snapshot() != savedJson;

    public static PlannerChoices Empty() => new();

    public static PlannerChoices FromJson(JsonElement saved)
    {
        if (saved.ValueKind != JsonValueKind.Object)
        {
            return new PlannerChoices();
        }

        ChoicesModel? model;
        try
        {
            model = saved.Deserialize<ChoicesModel>(Options);
        }
        catch (JsonException)
        {
            model = null;
        }

        if (model == null)
        {
            return new PlannerChoices();
        }

        return Checked(
            model.Weapon,
            model.Offhand,
            model.SpellToggles,
            model.TarotCards,
            model.CorruptorTicks,
            model.CorruptorCounts ?? [],
            model.EnchantTicks,
            model.EnchantCounts ?? [],
            model.GearTicks);
    }

    public void ClearChanged() => savedJson = Snapshot();

    public JsonElement ToJson() =>
        JsonSerializer.SerializeToElement(
            new ChoicesModel(
                Weapon is { } weapon ? (int)weapon : null,
                Offhand is { } offhand ? (int)offhand : null,
                SpellToggles,
                TarotCards,
                CorruptorTicks,
                CorruptorCounts,
                EnchantTicks,
                EnchantCounts,
                GearTicks),
            Options);

    public static IReadOnlyList<string> ImportPaths(ServerAddress server) =>
        [ProjectSettings.GlobalizePath("user://" + OldFileName)];

    public static IReadOnlyDictionary<uint, PlannerChoices> ImportAll(ReadOnlySpan<byte> bytes) =>
        PlannerChoicesStore.ReadAll(bytes);

    // An undefined weapon or off-hand is no pick. A count is kept to 20, and a ticked one is at least 1.
    internal static PlannerChoices Checked(
        int? weapon,
        int? offhand,
        uint spellToggles,
        ulong tarotCards,
        uint corruptorTicks,
        IReadOnlyList<int> corruptorCounts,
        uint enchantTicks,
        IReadOnlyList<int> enchantCounts,
        uint gearTicks)
    {
        var choices = new PlannerChoices
        {
            Weapon = weapon is { } pickedWeapon && Enum.IsDefined((CombatWeapon)pickedWeapon)
                ? (CombatWeapon)pickedWeapon
                : null,
            Offhand = offhand is { } pickedOffhand && Enum.IsDefined((CombatOffhand)pickedOffhand)
                ? (CombatOffhand)pickedOffhand
                : null,
            SpellToggles = spellToggles,
            TarotCards = tarotCards,
            CorruptorTicks = corruptorTicks,
            EnchantTicks = enchantTicks,
            GearTicks = gearTicks,
        };
        for (var corruptor = 0; corruptor < choices.CorruptorCounts.Length; corruptor++)
        {
            choices.CorruptorCounts[corruptor] = CheckedCopies(corruptorCounts, corruptorTicks, corruptor);
        }

        for (var enchant = 0; enchant < choices.EnchantCounts.Length; enchant++)
        {
            choices.EnchantCounts[enchant] = CheckedCopies(enchantCounts, enchantTicks, enchant);
        }

        choices.ClearChanged();
        return choices;
    }

    private static int CheckedCopies(IReadOnlyList<int> counts, uint ticks, int bit)
    {
        var stored = bit < counts.Count ? counts[bit] : 0;
        var ticked = ((ticks >> bit) & 1) != 0;
        return stored > MostCopies ? MostCopies
            : stored < 0 ? 0
            : ticked && stored == 0 ? 1
            : stored;
    }

    private string Snapshot() => ToJson().GetRawText();

    public void ToggleSpell(BuffKind kind) => SpellToggles ^= 1u << (int)kind;

    public void ToggleCard(TarotCard card) => TarotCards ^= 1ul << (int)card;

    // Ticking one with no copies gives it one; unticking keeps the count for next time.
    public void ToggleCorruptor(int corruptor)
    {
        CorruptorTicks ^= 1u << corruptor;
        if ((CorruptorTicks & (1u << corruptor)) != 0 && CorruptorCounts[corruptor] == 0)
        {
            CorruptorCounts[corruptor] = 1;
        }
    }

    public void ToggleEnchant(int enchant)
    {
        EnchantTicks ^= 1u << enchant;
        if ((EnchantTicks & (1u << enchant)) != 0 && ItemEffects.Enchants[enchant].Counted
            && EnchantCounts[enchant] == 0)
        {
            EnchantCounts[enchant] = 1;
        }
    }

    public void ToggleGear(int gear) => GearTicks ^= 1u << gear;

    public void SetCorruptorCount(int corruptor, int count) =>
        CorruptorCounts[corruptor] = Math.Clamp(count, 1, MostCopies);

    public void SetEnchantCount(int enchant, int count) => EnchantCounts[enchant] = Math.Clamp(count, 1, MostCopies);

    private sealed record ChoicesModel(
        int? Weapon,
        int? Offhand,
        uint SpellToggles,
        ulong TarotCards,
        uint CorruptorTicks,
        int[]? CorruptorCounts,
        uint EnchantTicks,
        int[]? EnchantCounts,
        uint GearTicks);
}

// The old TLGPlanner.dat, read once to import every character's picks; the client now keeps them as JSON. A format word
// and a record count, then the records, all 32-bit little-endian words. Format 1 records hold the character number,
// weapon and off-hand; format 2 adds the spell toggles and the tarot cards as two words; format 3 adds the corruptor
// ticks and a count byte for each corruptor, padded to 28; format 4 adds the enchant ticks, a count byte for each
// enchant padded to 16, and the gear ticks.
public static class PlannerChoicesStore
{
    private const int NewestFormat = 4;
    private const int HeaderSize = 8;
    private const int MostRecords = 256;
    private const int CorruptorCountSlots = 28;
    private const int EnchantCountSlots = 16;

    private static readonly int[] RecordSizes = [0, 12, 24, 56, 80];

    // A damaged file holds nothing. Character 0 isn't created yet, so it has no choices.
    public static IReadOnlyDictionary<uint, PlannerChoices> ReadAll(ReadOnlySpan<byte> file)
    {
        var all = new Dictionary<uint, PlannerChoices>();
        if (file.Length < HeaderSize)
        {
            return all;
        }

        var format = BinaryPrimitives.ReadUInt32LittleEndian(file);
        var count = BinaryPrimitives.ReadUInt32LittleEndian(file[4..]);
        if (format is < 1 or > NewestFormat || count > MostRecords
            || file.Length < HeaderSize + count * RecordSizes[format])
        {
            return all;
        }

        var size = RecordSizes[format];
        for (var index = 0; index < count; index++)
        {
            var record = file.Slice(HeaderSize + index * size, size);
            var character = BinaryPrimitives.ReadUInt32LittleEndian(record);
            if (character != 0)
            {
                all.TryAdd(character, Read(record, (int)format));
            }
        }

        return all;
    }

    // What an older format doesn't hold is left empty.
    private static PlannerChoices Read(ReadOnlySpan<byte> bytes, int format)
    {
        var spellToggles = format >= 2 ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[12..]) : 0;
        var cards = format >= 2
            ? ((ulong)BinaryPrimitives.ReadUInt32LittleEndian(bytes[20..]) << 32)
            | BinaryPrimitives.ReadUInt32LittleEndian(bytes[16..])
            : 0;
        var corruptorTicks = format >= 3 ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[24..]) : 0;
        var corruptorCounts = format >= 3 ? Counts(bytes.Slice(28, CorruptorCountSlots)) : Array.Empty<int>();
        var enchantTicks = format >= 4 ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[56..]) : 0;
        var enchantCounts = format >= 4 ? Counts(bytes.Slice(60, EnchantCountSlots)) : Array.Empty<int>();
        var gearTicks = format >= 4 ? BinaryPrimitives.ReadUInt32LittleEndian(bytes[76..]) : 0;
        return PlannerChoices.Checked(
            BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]),
            BinaryPrimitives.ReadInt32LittleEndian(bytes[8..]),
            spellToggles,
            cards,
            corruptorTicks,
            corruptorCounts,
            enchantTicks,
            enchantCounts,
            gearTicks);
    }

    private static int[] Counts(ReadOnlySpan<byte> stored)
    {
        var counts = new int[stored.Length];
        for (var index = 0; index < stored.Length; index++)
        {
            counts[index] = stored[index];
        }

        return counts;
    }
}
