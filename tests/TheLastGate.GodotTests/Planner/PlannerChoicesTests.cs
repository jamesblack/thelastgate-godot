using System.Text.Json;
using GdUnit4;
using TheLastGate.Planner;
using TheLastGate.Rules;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Planner;

[TestSuite]
public sealed class PlannerChoicesTests
{
    private readonly Dictionary<uint, PlannerChoices> saved = [];
    private TempFolder folder = null!;

    private string FilePath => Path.Combine(folder.FolderPath, "TLGPlanner.dat");

    [BeforeTest]
    public void MakeAFolder()
    {
        folder = new TempFolder();
        saved.Clear();
    }

    [AfterTest]
    public void DeleteTheFolder() => folder.Dispose();

    [TestCase]
    public void AMissingFile_HasNoChoices()
    {
        var loaded = Load(1234);

        AssertThat(loaded.Weapon).IsNull();
        AssertThat(loaded.Offhand).IsNull();
    }

    [TestCase]
    public void SavedChoices_LoadBack()
    {
        AssertThat(Save(1234, Choices(CombatWeapon.Axe, CombatOffhand.Shield))).IsTrue();

        var loaded = Load(1234);

        AssertThat(loaded.Weapon).IsEqual(CombatWeapon.Axe);
        AssertThat(loaded.Offhand).IsEqual(CombatOffhand.Shield);
    }

    [TestCase]
    public void Characters_AreKeptApart()
    {
        Save(11, Choices(CombatWeapon.Dagger, CombatOffhand.DualWield));
        Save(22, Choices(CombatWeapon.Staff, CombatOffhand.None));
        Save(11, Choices(CombatWeapon.Sword, CombatOffhand.Shield));

        var first = Load(11);
        var second = Load(22);

        AssertThat(first.Weapon).IsEqual(CombatWeapon.Sword);
        AssertThat(first.Offhand).IsEqual(CombatOffhand.Shield);
        AssertThat(second.Weapon).IsEqual(CombatWeapon.Staff);
        AssertThat(second.Offhand).IsEqual(CombatOffhand.None);
        AssertThat(Load(33).Weapon).IsNull();
    }

    [TestCase]
    public void OutOfRangeValues_AreIgnored()
    {
        WriteWords(1, 1, 1234, (uint)Enum.GetValues<CombatWeapon>().Length, unchecked((uint)-5));

        var loaded = Load(1234);

        AssertThat(loaded.Weapon).IsNull();
        AssertThat(loaded.Offhand).IsNull();
    }

    [TestCase]
    public void SpellsAndCards_RoundTrip()
    {
        var saved = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        saved.SpellToggles = 0x5;
        saved.TarotCards = (1ul << 22) | (1ul << 43);

        AssertThat(Save(7, saved)).IsTrue();
        var loaded = Load(7);

        AssertThat(loaded.Weapon).IsEqual(CombatWeapon.Sword);
        AssertThat(loaded.Offhand).IsEqual(CombatOffhand.Shield);
        AssertThat(loaded.SpellToggles).IsEqual(0x5u);
        AssertThat(loaded.TarotCards).IsEqual(saved.TarotCards);
    }

    [TestCase]
    public void AFormatOneFile_KeepsWeaponAndOffhand()
    {
        WriteFormatOneFile();

        var loaded = Load(7);

        AssertThat(loaded.Weapon).IsEqual(CombatWeapon.Sword);
        AssertThat(loaded.Offhand).IsEqual(CombatOffhand.Shield);
        AssertThat(loaded.SpellToggles).IsEqual(0u);
        AssertThat(loaded.TarotCards).IsEqual(0ul);
    }

    [TestCase]
    public void Corruptors_RoundTrip()
    {
        var saved = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        saved.CorruptorTicks = 0x5;
        saved.CorruptorCounts[0] = 2;
        saved.CorruptorCounts[1] = 4;
        saved.CorruptorCounts[2] = 7;
        saved.CorruptorCounts[TreeEffects.CorruptorCount - 1] = 20;

        AssertThat(Save(7, saved)).IsTrue();
        var loaded = Load(7);

        AssertThat(loaded.CorruptorTicks).IsEqual(0x5u);
        AssertThat(loaded.CorruptorCounts[0]).IsEqual(2);
        AssertThat(loaded.CorruptorCounts[1]).IsEqual(4);
        AssertThat(loaded.CorruptorCounts[2]).IsEqual(7);
        AssertThat(loaded.CorruptorCounts[3]).IsEqual(0);
        AssertThat(loaded.CorruptorCounts[TreeEffects.CorruptorCount - 1]).IsEqual(20);
    }

    [TestCase]
    public void AFormatTwoFile_LoadsWithoutCorruptors()
    {
        WriteWords(2, 1, 7, (uint)CombatWeapon.Sword, (uint)CombatOffhand.Shield, 0x5, 0x400000, 0x800);

        var loaded = Load(7);

        AssertThat(loaded.Weapon).IsEqual(CombatWeapon.Sword);
        AssertThat(loaded.Offhand).IsEqual(CombatOffhand.Shield);
        AssertThat(loaded.SpellToggles).IsEqual(0x5u);
        AssertThat(loaded.TarotCards).IsEqual((0x800ul << 32) | 0x400000);
        AssertThat(loaded.CorruptorTicks).IsEqual(0u);
        AssertThat(loaded.CorruptorCounts.Distinct().ToArray()).ContainsExactly(0);
    }

    [TestCase]
    public void CorruptorCounts_AreKeptBetweenOneTickedAnd20()
    {
        var saved = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        saved.CorruptorTicks = 0x7;
        saved.CorruptorCounts[0] = 0;
        saved.CorruptorCounts[1] = 21;
        saved.CorruptorCounts[2] = 5;
        saved.CorruptorCounts[3] = 30;

        AssertThat(Save(7, saved)).IsTrue();
        var loaded = Load(7);

        AssertThat(loaded.CorruptorCounts.Take(4)).ContainsExactly(1, 20, 5, 20);
    }

    [TestCase]
    public void Items_RoundTrip()
    {
        var saved = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        saved.EnchantTicks = 0x41;
        saved.EnchantCounts[0] = 2;
        saved.EnchantCounts[6] = 5;
        saved.GearTicks = 0x100001;

        AssertThat(Save(7, saved)).IsTrue();
        var loaded = Load(7);

        AssertThat(loaded.EnchantTicks).IsEqual(0x41u);
        AssertThat(loaded.EnchantCounts[0]).IsEqual(2);
        AssertThat(loaded.EnchantCounts[6]).IsEqual(5);
        AssertThat(loaded.EnchantCounts[1]).IsEqual(0);
        AssertThat(loaded.GearTicks).IsEqual(0x100001u);
    }

    [TestCase]
    public void AFormatThreeFile_LoadsWithoutItems()
    {
        WriteWords(
            3,
            1,
            7,
            (uint)CombatWeapon.Sword,
            (uint)CombatOffhand.Shield,
            0x5,
            0x400000,
            0x800,
            0x3,
            0x0402,
            0,
            0,
            0,
            0,
            0,
            0);

        var loaded = Load(7);

        AssertThat(loaded.Weapon).IsEqual(CombatWeapon.Sword);
        AssertThat(loaded.SpellToggles).IsEqual(0x5u);
        AssertThat(loaded.CorruptorTicks).IsEqual(0x3u);
        AssertThat(loaded.CorruptorCounts[0]).IsEqual(2);
        AssertThat(loaded.CorruptorCounts[1]).IsEqual(4);
        AssertThat(loaded.EnchantTicks).IsEqual(0u);
        AssertThat(loaded.GearTicks).IsEqual(0u);
        AssertThat(loaded.EnchantCounts.Distinct().ToArray()).ContainsExactly(0);
    }

    [TestCase]
    public void EnchantCounts_AreKeptBetweenOneTickedAnd20()
    {
        var saved = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        saved.EnchantTicks = 0x7;
        saved.EnchantCounts[0] = 0;
        saved.EnchantCounts[1] = 21;
        saved.EnchantCounts[2] = 5;
        saved.EnchantCounts[3] = 30;

        AssertThat(Save(7, saved)).IsTrue();
        var loaded = Load(7);

        AssertThat(loaded.EnchantCounts.Take(4)).ContainsExactly(1, 20, 5, 20);
    }

    [TestCase]
    public void ToJsonThenFromJson_KeepsEveryChoice()
    {
        var choices = Choices(CombatWeapon.Sword, CombatOffhand.Shield);
        choices.SpellToggles = 0x5;
        choices.TarotCards = (1ul << 22) | (1ul << 43);
        choices.CorruptorTicks = 0x3;
        choices.CorruptorCounts[0] = 2;
        choices.CorruptorCounts[1] = 4;
        choices.EnchantTicks = 0x41;
        choices.EnchantCounts[0] = 3;
        choices.EnchantCounts[6] = 5;
        choices.GearTicks = 0x100001;

        var loaded = PlannerChoices.FromJson(choices.ToJson());

        AssertThat(loaded.ToJson().GetRawText()).IsEqual(choices.ToJson().GetRawText());
        AssertThat(loaded.Changed).IsFalse();
    }

    [TestCase]
    public void FromJson_RepairsUndefinedWeaponsAndCounts()
    {
        using var document = JsonDocument.Parse(
            """{"weapon":999,"offhand":-5,"corruptorTicks":3,"corruptorCounts":[0,30,-2],"enchantCounts":null}""");

        var loaded = PlannerChoices.FromJson(document.RootElement);

        AssertThat(loaded.Weapon).IsNull();
        AssertThat(loaded.Offhand).IsNull();
        AssertThat(loaded.CorruptorCounts.Take(3)).ContainsExactly(1, 20, 0);
        AssertThat(loaded.EnchantCounts.Distinct().ToArray()).ContainsExactly(0);
    }

    [TestCase]
    public void FromJson_OfAMissingElement_IsEmpty() => AssertThat(PlannerChoices.FromJson(default).Weapon).IsNull();

    [TestCase]
    public void FromJson_OfSomethingElse_IsEmpty()
    {
        using var document = JsonDocument.Parse("[1,2]");

        AssertThat(PlannerChoices.FromJson(document.RootElement).Weapon).IsNull();
    }

    [TestCase]
    public void Changed_IsTrueAfterAToggle_AndFalseAfterClearChanged()
    {
        var choices = PlannerChoices.Empty();
        AssertThat(choices.Changed).IsFalse();

        choices.ToggleGear(3);
        AssertThat(choices.Changed).IsTrue();

        choices.ClearChanged();
        AssertThat(choices.Changed).IsFalse();
    }

    [TestCase]
    public void ImportAll_ReadsEveryRecordOfTheOldFile()
    {
        Save(11, Choices(CombatWeapon.Dagger, CombatOffhand.DualWield));
        Save(22, Choices(CombatWeapon.Staff, CombatOffhand.None));

        var all = PlannerChoices.ImportAll(File.ReadAllBytes(FilePath));

        AssertThat(all.Keys).ContainsExactlyInAnyOrder(11u, 22u);
        AssertThat(all[22].Weapon).IsEqual(CombatWeapon.Staff);
    }

    private bool Save(uint character, PlannerChoices choices)
    {
        saved[character] = choices;
        File.WriteAllBytes(FilePath, OldPlannerFile.Write(saved));
        return true;
    }

    private PlannerChoices Load(uint character) =>
        File.Exists(FilePath) && PlannerChoicesStore.ReadAll(File.ReadAllBytes(FilePath))
            .TryGetValue(character, out var found)
            ? found
            : new PlannerChoices();

    private static PlannerChoices Choices(CombatWeapon weapon, CombatOffhand offhand) =>
        new() { Weapon = weapon, Offhand = offhand };

    private void WriteFormatOneFile() => WriteWords(1, 1, 7, (uint)CombatWeapon.Sword, (uint)CombatOffhand.Shield);

    private void WriteWords(params uint[] words) =>
        File.WriteAllBytes(FilePath, words.SelectMany(BitConverter.GetBytes).ToArray());
}
