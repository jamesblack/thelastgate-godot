using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace TheLastGate.Help;

public enum GearSlot
{
    Weapon,
    Helmet,
    Chest,
    Cloak,
    Gloves,
    Boots,
    Accessory,
}

public enum EnchantReach
{
    SlotOnly,
    ArmorPieces,
    AnyGear,
}

public sealed record EnchantRecipe(int Number, string FirstGem, string SecondGem, string Effect, int TalismanSprite);

public sealed record CorruptorEntry(string Name, string Effect, int Sprite);

public sealed record CorruptorGroup(string Title, IReadOnlyList<CorruptorEntry> Corruptors);

public sealed record TarotEntry(string Name, string Upright, string Reversed, int UprightSprite, int ReversedSprite);

// Copied from the server's gendefs.h (EN_* slot lists, DESC_EN_*, DESC_<card>), use_talisman's gem table in
// helper.c and sk_corrupt in skill.c. The server never sends any of it, so /server-changes has to flag edits there.
public static class HelpTopics
{
    private const int GemCount = 13;
    private const int FirstUprightCard = 2800;
    private const int FirstReversedCard = 3800;
    private const int CorruptorsPerTree = 12;

    private static readonly string[] Gems =
    [
        "Sapphire", "Ruby", "Amethyst", "Topaz", "Emerald", "Diamond", "Spinel", "Citrine", "Opal", "Aquamarine",
        "Beryl", "Zircon", "Sphalerite",
    ];

    // sk_corrupt runs through the class trees in their TSK_* order, a node's worth each; the rest belong to no tree.
    private static readonly string[] CorruptorTrees =
    [
        "Seyan'du", "Arch-Templar", "Skald", "Warrior", "Sorcerer", "Summoner", "Arch-Harakim", "Braver", "Lycanthrope",
    ];

    private static readonly string[] TarotNames =
    [
        "The Fool", "The Magician", "The High Priestess", "The Empress", "The Emperor", "The Hierophant",
        "The Lovers", "The Chariot", "Strength", "The Hermit", "Wheel of Fortune", "Justice", "The Hanged Man",
        "Death", "Temperance", "The Devil", "The Tower", "The Star", "The Moon", "The Sun", "Judgement", "The World",
    ];

    private static readonly Dictionary<GearSlot, int[]> SlotOnly = new()
    {
        [GearSlot.Weapon] = [49, 62, 66, 67, 77, 87],
        [GearSlot.Helmet] = [3, 14, 25, 32, 60, 71, 82, 85],
        [GearSlot.Chest] = [2, 16, 23, 33, 35, 74, 81, 90],
        [GearSlot.Cloak] = [5, 10, 21, 31, 41, 56, 61, 75],
        [GearSlot.Gloves] = [8, 19, 29, 38, 46, 53, 59, 86],
        [GearSlot.Boots] = [4, 15, 30, 37, 65, 70, 72, 88],
        [GearSlot.Accessory] = [11, 22, 54, 79, 80, 83],
    };

    private static readonly int[] ArmorPieces = [7, 26, 52, 63, 68, 89];

    private static readonly string[] EnchantEffects =
    [
        "Braveness +4",
        "10% more total Armor Value.",
        "Healing items are 50% more effective.",
        "Cannot trigger floor traps.",
        "10% less effect of debuffs on you.",
        "3% more total Braveness.",
        "AoE Bonus +1",
        "10% more effect of Weakens and Slows you inflict.",
        "Move Speed +10",
        "20% less reservation of hitpoints, endurance, or mana.",
        "+5% chance for your minions to inflict critical hits.",
        "WV & AV +2",
        "Willpower +4",
        "Halves the duration of Healing Sickness applied to you.",
        "Cannot step on death traps.",
        "10% of total Armor Value is granted as additional Resistance.",
        "3% more total Willpower.",
        "Mana +30",
        "10% more effect of your Cleaves and Blasts.",
        "Cast Speed +5",
        "10% more effect of Resistance.",
        "Cannot lose focus.",
        "20% of damage taken is dealt to your Endurance before Hitpoints.",
        "Intuition +4",
        "Grants infravision.",
        "10% increased maximum Endurance.",
        "3% more total Intuition.",
        "Spellpower +1",
        "10% more effect of Blinds and Curses you inflict.",
        "20% more effect of your Stealth skill.",
        "20% more total cast speed.",
        "20% less cost of skills and spells.",
        "20% of damage taken is dealt to your Mana before Hitpoints.",
        "Agility +4",
        "10% of total Armor Value is granted as additional Immunity.",
        "3% more total Agility.",
        "Movement speed cannot fall below 1.50.",
        "10% more effect of Bleeds and Poisons you inflict.",
        "Atk Speed +5",
        "Weapon Value +3",
        "Your Stealth skill ignores light penalties.",
        "Parry Bonus +4",
        "Strength +4",
        "3% more total Strength.",
        "Hitpoints +30",
        "10% more chance to critical hit.",
        "Endurance +30",
        "Hit Bonus +4",
        "Base Crit +1",
        "Armor Value +3",
        "All Attribs +2",
        "10% increased maximum Mana.",
        "10% more effect of Warcries and Zephyrs you inflict.",
        "Grants unreduced regeneration rates while walking.",
        "Hit & Parry +2",
        "10% of damage taken from hits is staggered over 5 seconds.",
        "Item is indestructible.",
        "Spell Apt +5",
        "20% more total attack speed.",
        "Recovery from your Meditate skill is also applied to your Hitpoints.",
        "You take 50% less damage from attacks if your chance to avoid being hit is at least 90%.",
        "Restore 1 Mana upon hitting an enemy.",
        "Restore 2 Mana upon being hit by an enemy.",
        "Crit Multi +10",
        "30% more total Movement Speed.",
        "Attacks with this weapon cannot miss if your chance to hit is at least 90%.",
        "Restore 1 Endurance upon hitting an enemy.",
        "Restore 2 Endurance upon being hit by an enemy.",
        "All Speed +3",
        "Your Movement Speed cannot fall below 3.00 while underwater.",
        "Recovery from your Rest skill is also applied to your Mana.",
        "You can always escape from combat.",
        "Top Damage +6",
        "Reduces extra damage taken from enemy critical hits by 50%.",
        "20% of Thorns is triggered upon parrying.",
        "Crit Bonus +25",
        "Restore 1 hitpoints upon hitting an enemy.",
        "Thorns +5",
        "5% more damage dealt.",
        "5% less damage taken.",
        "Enemies beside and behind you no longer gain a bonus to hitting you.",
        "Your Perception skill is 50% stronger.",
        "20% reduced damage taken from damage over time.",
        "2% more total attributes.",
        "Your Glow score affects your minions instead of you.",
        "10% more effect of heals and regens you apply.",
        "10% more total Spellpower Bonus.",
        "50% less damage taken from being underwater.",
        "10% increased maximum Hitpoints.",
        "20% more effect of recovery from all sources.",
        "Cooldown +5",
    ];

    private static readonly (string Upright, string Reversed)[] TarotEffects =
    [
        ("Grants applied soulstone and enchantment while equipped. Soulstones applied to this card behave strangely.",
            "When equipped, your attributes become the average of all attributes, plus 5%."),
        ("When equipped, secondary effects of Intuition and Strength are equal to the higher of the two.",
            "When equipped, your Economize skill no longer reduces the Mana cost of skills, and instead increases your Cooldown rate."),
        ("When equipped, 30% of damage taken is dealt to Mana before Hitpoints.",
            "When equipped, your Magic Shield and Magic Shell are now passive and regenerate quickly, but are more fragile. You cannot gain Magic Shield or Magic Shell from other sources."),
        ("When equipped, your Magic Shield spell is replaced with Magic Shell. Magic Shell grants a temporary Resistance and Immunity bonus.",
            "When equipped, your Lethargy skill reserves life instead of mana."),
        ("When equipped, your Slow spell is replaced with Stymie. Stymie reduces enemy Cooldown Rate.",
            "When equipped, your Warcry skill is replaced with Rally. Rally grants nearby allies a buff which improves all attributes."),
        ("When equipped, Immunize and Inoculate from your Dispel spell lasts four times as long, but your Dispel spell can only remove a single buff or debuff at a time.",
            "When equipped, your Ghost Companion has 20% more Weapon Value and Armor Value, but has a 20% chance to miss when it should have hit."),
        ("When equipped, your Weapon Value and Armor Value become the average of your Weapon Value and Armor Value.",
            "When equipped, your Hit Score and Parry Score become the average of your Hit Score and Parry Score."),
        ("When equipped, your Blind skill is replaced with Douse. Douse reduces your target's stealth and spellpower bonus.",
            "When equipped, your debuffs ignore 30% of target resistance and immunity, but are 20% weaker once applied."),
        ("When equipped, reduces your attack speed, cast speed, and cooldown recovery speed by 10%, but grants 25% more damage with hits.",
            "When equipped, you have 20% more Weapon Value, but 10% less hit score."),
        ("When equipped, you have 20% more Armor Value, but 20% less Resistance and Immunity.",
            "When equipped, your Pact skill reserves and functions based off of reserved mana instead of hitpoints, but provides less of a benefit while active."),
        ("When equipped, your critical hit chance is reduced by 25%, but you have 25% more critical hit multiplier.",
            "When equipped, you take 25% less damage from melee attacks, but have a 25% chance to be hit when you would have parried."),
        ("When equipped, your Cleave skill no longer inflicts Bleeding and instead inflicts Aggravate, causing the target to take additional damage for 20 seconds.",
            "When equipped, your Leap skill no longer repeats. Leap now always deals a critical hit and stuns everything it hits."),
        ("When equipped, 33% of your Resistance is instead used to reduce the strength of incoming enemy spells.",
            "When equipped, you have 25% more Top Damage, but 10% less Weapon Value."),
        ("When equipped, your Weaken skill is replaced with Crush. Crush reduces a target's Armor Value, but no longer reduces enemy Weapon Value.",
            "When equipped, your Zephyr skill no longer triggers on hit, and instead triggers when an enemy attacks you."),
        ("When equipped, your Taunts last three times as long, but enemy damage reduction from taunt is halved.",
            "When equipped, 10% more Weapon Value per stack of Healing Sickness on you. The maximum healing sickness you can receive is increased by 1 stack."),
        ("When equipped, 33% of all skill and spell costs are instead taken from your Hitpoints.",
            "When equipped, your Shadow Copy deals 25% more damage and takes 25% less damage, but while your Shadow Copy is active you deal 10% less damage and take 10% more damage."),
        ("When equipped, your Curse spell is replaced with Focus. Focus grants additional Cooldown Rate.",
            "When equipped, your Poison spell is replaced with Venom. Venom deals half as much damage, but it reduces enemy Immunity and can stack up to three times."),
        ("When equipped, your Heal spell is replaced with Regen. Regen grants a buff which regenerates the target's Hitpoints over 20 seconds.",
            "When equipped, your Spellpower Bonus affects active skills instead of active spells."),
        ("When equipped, life regeneration is instead applied as mana regeneration while able to recover mana.",
            "When equipped, your Tactics skill has 1% increased effect per 50 uncapped mana, but you lose 0.2% of current mana per second per 50 uncapped mana."),
        ("When equipped, endurance regeneration is instead applied as life regeneration while able to recover life.",
            "When equipped, the effectiveness of your Regenerate, Rest, and Meditate skills behave as if stationary while fighting, but as if fighting while stationary."),
        ("When equipped, your Blast spell deals 10% less damage but inflicts Scorch, causing the target to take additional damage for 20 seconds.",
            "When equipped, your Pulse spell no longer deals damage to enemies and instead heals allies with each pulse. It inflicts Charge instead of Shock to allies, granting them additional damage and damage reduction."),
        ("When equipped, mana regeneration is instead applied as endurance regeneration while able to recover endurance.",
            "When equipped, all two-handed weapons can be used one-handed, but you have 50% less effect of recovery from all sources."),
    ];

    private static readonly (string Name, int Sprite, string Effect)[] CorruptorEntries =
    [
        ("False Accuracy", 6685, "(+2) to Hit Score."),
        ("False Expertise", 6602, "(+1) to all Attributes."),
        ("False Avoidance", 6624, "(+2) to Parry Score."),
        ("False Absolution", 6604, "(+1%) more damage dealt for each buff or debuff on you."),
        ("False Rigor", 6689, "(+2%) increased total Hit Score."),
        ("False Scorn", 6606, "Your skills and spells ignore (+10%) of enemy immunity."),
        ("False Determination", 6615, "Gain (+1) to Weapon and Armor Value for every 150 total attributes."),
        ("Master of None", 6704, "(+5) to all Skill limits."),
        ("False Brilliance", 6623, "Gain (+1) to Spellpower Bonus for every 150 total attributes."),
        ("False Enigmatic", 6610, "(+10%) less effect of debuffs on you."),
        ("False Flexibility", 6695, "(+2%) increased total Parry Score."),
        ("False Penance", 6612, "(+1%) less damage taken for each buff or debuff on you."),
        ("False Ravager", 6697, "(+3) to Top Damage."),
        ("False Might", 6614, "(+3) to Strength."),
        ("False Toughness", 6603, "(+2) to Armor Value."),
        ("False Bulwark", 6612, "(+15%) less Top Damage taken from enemies attacking you."),
        ("False Vanquisher", 6701, "(+5%) increased total Top Damage."),
        ("Goliath", 6630, "(+15%) increased effect of stats granted by Greataxes."),
        ("False Barbarism", 6625, "Your active melee skills gain an additional (+10%) Strength bonus."),
        ("False Strength", 6620, "(+3%) increased total Strength. (+5) to Strength Limit."),
        ("False Overlord", 6619, "(+1%) increased effect of Warcry for every 20 total Strength."),
        ("Full Cover", 6621, "(+15%) incresed effect of stats granted by Shields."),
        ("False Unbreakable", 6611, "(+5%) increased total Armor Value."),
        ("False Fortitude", 6622, "(+1%) increased effect of Safeguard for every 20 total Armor Value."),
        ("False Decisiveness", 6688, "(+1%) to Base Critical Hit Chance."),
        ("False Dexterity", 6626, "(+3) to Agility."),
        ("False Sanctity", 6667, "(+2) to Immunity."),
        ("False Litheness", 6634, "(+25%) reduced extra damage taken from enemy critical strikes."),
        ("False Brutality", 6631, "(+10%) to Critical Hit Multiplier."),
        ("Monkey Grip", 6630, "(+15%) increased effect of stats granted by Twohanders."),
        ("False Nocturne", 6687, "(+1%) increased effect of Precision for every 20 total Agility."),
        ("False Agility", 6632, "(+3%) increased total Agility. (+5) to Agility Limit."),
        ("False Celerity", 6625, "Your active melee skills gain an additional (+10%) Agility bonus."),
        ("Towering Presence", 6672, "(+15%) increased effect of passive aura abilities."),
        ("False Indifference", 6681, "(+5%) increased total Immunity."),
        ("False Bastion", 6628, "(+10%) reduced reservation of hitpoints, endurance, or mana."),
        ("False Rapidity", 6637, "(+3) to Attack speed."),
        ("False Ruffian", 6638, "(+2) to Strength & (+2) to Agility."),
        ("False Stamina", 6627, "(+15) to Maximum Endurance."),
        ("False Dismissal", 6648, "(+1%) increased effect of Immunity for every 20 uncapped Attack Speed."),
        ("False Swiftness", 6641, "(+10%) incressed total Attack Speed."),
        ("Axeman", 6630, "(+15%) increased effect of stats granted by Axes."),
        ("False Slayer", 6696, "(+1%) increased power of Leap for every 20 total Strength."),
        ("False Harrier", 6644, "(+2%) increased total Agility and Strength."),
        ("False Antagonizer", 6643, "(+1%) increased power of Blind for every 20 total Agility."),
        ("Severance", 6685, "(+15%) increased effect of stats granted by Dual Swords."),
        ("False Perseverance", 6635,
            "(+10%) increased Maximum Endurance. (+1%) of damage dealt is leeched as Endurance."),
        ("False Tenacity", 6636, "(+15%) of damage taken is dealt to your Endurance before Hitpoints."),
        ("False Passion", 6639, "(+2) to Spell Aptitude."),
        ("False Potency", 6650, "(+2) to Willpower & (+2) to Intuition."),
        ("False Quickstep", 6651, "(+3) to Movement Speed."),
        ("False Introspection", 6623, "Gain (+1) to Spellpower Bonus for every 50 total Spell Aptitude."),
        ("False Zealotry", 6647, "(+5%) increased total Spell Aptitude."),
        ("Assassin", 6630, "(+15%) increased effect of stats granted by Daggers."),
        ("False Toxins", 6652, "(+1%) increased power of Poison for every 20 total Intuition."),
        ("False Pragmatism", 6656, "(+2%) increased total Willpower and Intuition."),
        ("False Hex Master", 6655, "(+1%) increased power of Lethargy for every 20 total Willpower."),
        ("Skip Ahead", 6660,
            "Up to (+15%) of missing Health, Endurance & Mana is recovered when skill exhaustion ends."),
        ("False Fleet-Foot", 6659, "(+10%) increased total Movement Speed."),
        ("False Dodging", 6648, "(+1%) increased effect of Resistance for every 20 uncapped Movement Speed."),
        ("False Nimbleness", 6661, "(+3) to Cast Speed."),
        ("False Wisdom", 6662, "(+3) to Willpower."),
        ("False Barrier", 6667, "(+2) to Resistance."),
        ("Harpooner", 6630, "(+15%) increased effect of stats granted by Spears."),
        ("False Spellslinger", 6665, "(+10%) increased total Cast Speed."),
        ("False Tactician", 6666, "(+1%) increased effect of Tactics for every 20 uncapped Cast Speed."),
        ("False Mysticism", 6629, "Your active magic spells gain an additional (+10%) Willpower bonus."),
        ("False Willpower", 6668, "(+3%) increased total Willpower. (+5) to Willpower Limit."),
        ("False Shaper", 6669, "(+1%) increased effect of Companion Mastery for every 20 total Willpower."),
        ("Wraithlord", 6708, "(+2%) of damage dealt by you is leeched to your companions as Hitpoints."),
        ("False Constitution", 6681, "(+5%) increased total Resistance."),
        ("False Necromancy", 6703,
            "(+1%) of damage dealt by your companions is leeched by them and to you as Hitpoints."),
        ("False Composure", 6673, "(+2) to Cooldown Rate."),
        ("False Intellect", 6674, "(+3) to Intuition."),
        ("False Wellspring", 6675, "(+15) to Maximum Mana."),
        ("Repurpose", 6682, "(+15%) of uncapped Maximum Mana is converted into Maximum Hitpoints."),
        ("False Serenity", 6677, "(+5%) increased total Cooldown Rate."),
        ("Warlock", 6630, "(+15%) increased effect of stats granted by Staffs."),
        ("False Psychosis", 6679, "(+1%) increased power of Pulse for every 20 total Intuition."),
        ("False Intuition", 6680, "(+3%) increased total Intuition. (+5) to Intuition Limit."),
        ("False Concentration", 6629, "Your active magic spells gain an additional (+10%) Intuition bonus."),
        ("False Flow", 6623, "Gain (+1) Spellpower bonus for every 200 uncapped Maximum Mana."),
        ("False Perpetuity", 6683, "(+10%) increased Maximum Mana. (+1%) of damage dealt is leeched as Mana."),
        ("False Resourcefulness", 6684, "(+15%) of damage taken is dealt to your Mana before Hitpoints."),
        ("False Muscle", 6601, "(+2) to Weapon Value."),
        ("False Boldness", 6686, "(+3) to Braveness."),
        ("False Mindfulness", 6642, "(+2) to Spellpower Bonus."),
        ("False Perfectionism", 6691, "(+1%) increased effect of Finesse for every 20 total Weapon Value."),
        ("False Valor", 6605, "(+5%) increased total Weapon Value."),
        ("Madness", 6699, "(+2) to Spellpower Multiplier."),
        ("False Virtuosity", 6645, "Your passive skills gain an additional (+10%) Braveness bonus."),
        ("False Braveness", 6692, "(+3%) increased total Braveness. (+5) to Braveness Limit."),
        ("False Alacrity", 6640, "(+1%) increased power of Zephyr for every 20 total Braveness."),
        ("Swordsman", 6630, "(+15%) increased effect of stats granted by Swords."),
        ("False Wizardry", 6707, "(10%) increased total Spellpower Bonus."),
        ("Guardian Angel", 6694, "(+1%) increased power of Bless for every 20 total Braveness."),
        ("False Expanse", 6649, "(+1) to Area of Effect."),
        ("False Feast", 6663, "(+15) to Maximum Hitpoints."),
        ("False Sharkskin", 6613, "(+3) to Thorns."),
        ("Martial Artist", 6698, "(+5%) to Base Critical Hit Chance while unarmed."),
        ("False Pride", 6653, "(+25%) increased total Area of Effect."),
        ("False Greed", 6700,
            "Enemies affected by your debuffs grant (+1%) of damage taken as Hitpoints to the attacker."),
        ("False Lust", 6706, "(+25%) increased effect of recovery from all sources."),
        ("False Gluttony", 6671, "(+10%) increased Maximum Hitpoints. (+1%) of damage dealt is leeched as Hitpoints."),
        ("False Wrath", 6705, "(+1%) increased effect of bonus from Pact for every 100 uncapped Maximum Hitpoints."),
        ("False Sloth", 6618, "(+15%) of Thorns is triggered upon parrying."),
        ("False Envy", 6617, "(+10%) increased total Thorns score."),
        ("Wild Child", 6630, "(+15%) increased effect of stats granted by Claws."),
        ("Shackle", 6646, "(+1%) increased power of Slow for every 20 total Willpower."),
        ("Famine", 6657, "(+1%) increased power of Curse for every 20 total Intuition."),
        ("Burden", 6669, "(+1%) increased power of Weaken for every 20 total Agility."),
        ("Conquest", 6616, "(+1%) increased power of Cleave for every 20 total Strength."),
        ("Torment", 6652, "Damage dealt by Damage Over Time is dealt (+15%) faster."),
        ("Courage", 6690, "(+25%) reduced damage taken from enemy Thorns."),
        ("Ambidexterity", 6664, "(+10%) of total Weapon Value is granted as additional Cooldown Rate."),
        ("Razor Shell", 6618, "(+10%) of total Armor Value is granted as additional Thorns."),
        ("Redemption", 6609, "(+15%) of total Weapon and Armor Value is granted to your companions."),
        ("Steadfast", 6621, "Magic Shields and Shells affecting you take (+15%) reduced damage from enemies."),
        ("Censure", 6622, "(+5%) of damage taken from hits is staggered over 5 seconds."),
        ("Pestilence", 6606, "Your skills and spells ignore (+10%) of enemy resistance."),
        ("Ignorance", 6694, "(+20%) reduced effect of healing sickness on you."),
    ];

    private static readonly EnchantRecipe[] Recipes = BuildRecipes();

    public static IReadOnlyList<TarotEntry> Tarot { get; } = TarotNames
        .Select((name, card) => new TarotEntry(
            name,
            TarotEffects[card].Upright,
            TarotEffects[card].Reversed,
            FirstUprightCard + card,
            FirstReversedCard + card))
        .ToArray();

    public static IReadOnlyList<CorruptorGroup> Corruptors { get; } = CorruptorEntries
        .Select((entry, index) => (Entry: new CorruptorEntry(entry.Name, entry.Effect, entry.Sprite), Index: index))
        .GroupBy(item => Math.Min(item.Index / CorruptorsPerTree, CorruptorTrees.Length))
        .Select(group => new CorruptorGroup(
            group.Key < CorruptorTrees.Length ? $"{CorruptorTrees[group.Key]} tree" : "Other",
            group.Select(item => item.Entry).ToArray()))
        .ToArray();

    public static IEnumerable<EnchantRecipe> For(GearSlot slot, EnchantReach reach) =>
        reach switch
        {
            EnchantReach.SlotOnly => SlotOnly[slot].Select(Recipe),
            EnchantReach.ArmorPieces => IsArmor(slot) ? Shared(reach) : [],
            EnchantReach.AnyGear => Shared(reach),
            _ => throw new UnreachableException(),
        };

    public static IEnumerable<EnchantRecipe> Shared(EnchantReach reach) =>
        reach switch
        {
            EnchantReach.ArmorPieces => ArmorPieces.Select(Recipe),
            EnchantReach.AnyGear => Recipes.Where(recipe => !IsRestricted(recipe.Number)),
            EnchantReach.SlotOnly => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };

    private static bool IsArmor(GearSlot slot) => slot is not (GearSlot.Weapon or GearSlot.Accessory);

    private static bool IsRestricted(int number) =>
        ArmorPieces.Contains(number) || SlotOnly.Values.Any(numbers => numbers.Contains(number));

    public static EnchantRecipe Recipe(int number) => Recipes[number - 1];

    // The gem table is a triangle: each gem pairs with itself and every later gem in turn, and the 13th gem's
    // pairs come last, after the other twelve gems' 78.
    private static EnchantRecipe[] BuildRecipes()
    {
        var recipes = new EnchantRecipe[EnchantEffects.Length];
        var number = 1;
        for (var first = 0; first < GemCount - 1; first++)
        {
            for (var second = first; second < GemCount - 1; second++)
            {
                recipes[number - 1] = Make(number++, first, second);
            }
        }

        for (var first = 0; first < GemCount; first++)
        {
            recipes[number - 1] = Make(number++, first, GemCount - 1);
        }

        return recipes;
    }

    private static EnchantRecipe Make(int number, int first, int second) =>
        new(number, Gems[first], Gems[second], EnchantEffects[number - 1], TalismanSprite(number));

    private static int TalismanSprite(int number) => number switch
    {
        91 => 5872,
        > 78 => 5872 + (number - 78),
        _ => 5655 + number,
    };
}
