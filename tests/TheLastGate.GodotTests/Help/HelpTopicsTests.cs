using GdUnit4;
using TheLastGate.Help;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
public class HelpTopicsTests
{
    private const int EnchantCount = 91;

    private static readonly string[] Gems =
    [
        "Sapphire", "Ruby", "Amethyst", "Topaz", "Emerald", "Diamond", "Spinel", "Citrine", "Opal", "Aquamarine",
        "Beryl", "Zircon", "Sphalerite",
    ];

    [TestCase(1, "Sapphire", "Sapphire")]
    [TestCase(12, "Sapphire", "Zircon")]
    [TestCase(13, "Ruby", "Ruby")]
    [TestCase(14, "Ruby", "Amethyst")]
    [TestCase(24, "Amethyst", "Amethyst")]
    [TestCase(75, "Aquamarine", "Zircon")]
    [TestCase(78, "Zircon", "Zircon")]
    [TestCase(79, "Sapphire", "Sphalerite")]
    [TestCase(90, "Zircon", "Sphalerite")]
    [TestCase(91, "Sphalerite", "Sphalerite")]
    public void Recipe_MatchesTheServersGemTable(int number, string firstGem, string secondGem)
    {
        var recipe = HelpTopics.Recipe(number);

        AssertThat(recipe.FirstGem).IsEqual(firstGem);
        AssertThat(recipe.SecondGem).IsEqual(secondGem);
    }

    [TestCase]
    public void EveryPairOfGems_MakesOneEnchant()
    {
        var pairs = Enumerable.Range(1, EnchantCount)
            .Select(HelpTopics.Recipe)
            .Select(recipe => (Array.IndexOf(Gems, recipe.FirstGem), Array.IndexOf(Gems, recipe.SecondGem)))
            .ToList();

        AssertThat(pairs.All(pair => pair.Item1 >= 0 && pair.Item1 <= pair.Item2)).IsTrue();
        AssertThat(pairs.Distinct().Count()).IsEqual(EnchantCount);
    }

    [TestCase(1, 5656)]
    [TestCase(78, 5733)]
    [TestCase(79, 5873)]
    [TestCase(90, 5884)]
    [TestCase(91, 5872)]
    public void Recipe_ShowsTheTalismanTheServerMakes(int number, int sprite)
    {
        AssertThat(HelpTopics.Recipe(number).TalismanSprite).IsEqual(sprite);
    }

    [TestCase]
    public void Recipe_ShowsTheEffectForOneHandedGear()
    {
        AssertThat(HelpTopics.Recipe(1).Effect).IsEqual("Braveness +4");
        AssertThat(HelpTopics.Recipe(2).Effect).IsEqual("10% more total Armor Value.");
        AssertThat(HelpTopics.Recipe(6).Effect).IsEqual("3% more total Braveness.");
        AssertThat(HelpTopics.Recipe(77).Effect).IsEqual("Restore 1 hitpoints upon hitting an enemy.");
    }

    [TestCase]
    public void Chest_ListsItsOwnEnchantsThenArmorPiecesThenAnyGear()
    {
        AssertThat(Numbers(GearSlot.Chest, EnchantReach.SlotOnly)).ContainsExactly(2, 16, 23, 33, 35, 74, 81, 90);
        AssertThat(Numbers(GearSlot.Chest, EnchantReach.ArmorPieces)).ContainsExactly(7, 26, 52, 63, 68, 89);
        AssertThat(Numbers(GearSlot.Chest, EnchantReach.AnyGear)).Contains(1, 6, 51, 91);
    }

    [TestCase(GearSlot.Weapon)]
    [TestCase(GearSlot.Accessory)]
    public void WeaponsAndAccessories_TakeNoArmorPieceEnchants(GearSlot slot)
    {
        AssertThat(Numbers(slot, EnchantReach.ArmorPieces)).IsEmpty();
    }

    [TestCase]
    public void EveryEnchant_FitsSomeSlot_AndAnyGearMeansUnrestricted()
    {
        var shown = Enum.GetValues<GearSlot>()
            .SelectMany(slot => Enum.GetValues<EnchantReach>().SelectMany(reach => Numbers(slot, reach)))
            .Distinct()
            .Order()
            .ToList();
        var restricted = Enum.GetValues<GearSlot>()
            .SelectMany(slot => Numbers(slot, EnchantReach.SlotOnly).Concat(Numbers(slot, EnchantReach.ArmorPieces)))
            .ToHashSet();

        AssertThat(shown).ContainsExactly(Enumerable.Range(1, EnchantCount));
        AssertThat(Numbers(GearSlot.Boots, EnchantReach.AnyGear).Any(restricted.Contains)).IsFalse();
    }

    [TestCase]
    public void Tarot_HasEveryCardWithItsUprightAndReversedSprites()
    {
        var tarot = HelpTopics.Tarot;

        AssertThat(tarot.Count).IsEqual(22);
        AssertThat(tarot[0].Name).IsEqual("The Fool");
        AssertThat(tarot[0].UprightSprite).IsEqual(2800);
        AssertThat(tarot[0].ReversedSprite).IsEqual(3800);
        AssertThat(tarot[21].Name).IsEqual("The World");
        AssertThat(tarot[21].UprightSprite).IsEqual(2821);
        AssertThat(tarot[0].Reversed)
            .IsEqual("When equipped, your attributes become the average of all attributes, plus 5%.");
    }

    [TestCase]
    public void Corruptors_AreGroupedTwelveToAClassTree_ThenTheRest()
    {
        var groups = HelpTopics.Corruptors;

        AssertThat(groups.Select(group => group.Title).ToList())
            .ContainsExactly(
                "Seyan'du tree",
                "Arch-Templar tree",
                "Skald tree",
                "Warrior tree",
                "Sorcerer tree",
                "Summoner tree",
                "Arch-Harakim tree",
                "Braver tree",
                "Lycanthrope tree",
                "Other");
        AssertThat(groups.Take(9).All(group => group.Corruptors.Count == 12)).IsTrue();
        AssertThat(groups[9].Corruptors.Count).IsEqual(13);
        AssertThat(groups[0].Corruptors[0])
            .IsEqual(new CorruptorEntry("False Accuracy", "(+2) to Hit Score.", 6685));
        AssertThat(groups[0].Corruptors[3].Effect)
            .IsEqual("(+1%) more damage dealt for each buff or debuff on you.");
    }

    private static List<int> Numbers(GearSlot slot, EnchantReach reach) =>
        HelpTopics.For(slot, reach).Select(recipe => recipe.Number).ToList();
}
