using System.Collections.Generic;

namespace TheLastGate.Items.Seen;

// Every row item_info in the server's skill_driver.c can print for an item, in its order: at_name, then the first
// MAXSKILL (50) names of skilltab in skill.c, then the fixed rows. /server-changes has to flag edits there.
public static class ItemStatNames
{
    public const string Complexity = "Complexity";
    public const string MinRank = "Min. Rank";

    public static readonly IReadOnlyList<string> All =
    [
        "Braveness", "Willpower", "Intuition", "Agility", "Strength",
        "Hitpoints", "Endurance", "Mana",
        "Hand to Hand", "Precision", "Dagger", "Sword", "Axe", "Staff", "Two-Handed", "Zephyr", "Stealth",
        "Perception", "Metabolism", "Magic Shield", "Tactics", "Repair", "Finesse", "Lethargy", "Shield", "Protect",
        "Enhance", "Slow", "Curse", "Bless", "Pact", "Resistance", "Blast", "Dispel", "Heal", "Ghost Companion",
        "Regenerate", "Rest", "Meditate", "Aria", "Immunity", "Surround Hit", "Economize", "Warcry", "Dual Wield",
        "Blind", "Gear Mastery", "Safeguard", "Cleave", "Weaken", "Poison", "Pulse", "Proximity",
        "Companion Mastery", "Shadow Copy", "Haste", "Taunt", "Leap",
        "Armor Value", "Weapon Value", "Base Crit", "Hit Bonus", "Parry Bonus", "Dmg Bonus", "Dmg Reduce",
        "Crit Bonus", "Crit Multi", "Top Damage", "Thorns", "AoE Bonus", "All Speed", "Move Speed", "Atk Speed",
        "Cast Speed", "Spell Bonus", "Spell Mod", "Spell Apt", "Cooldown", "Glow", "HP Regen", "End Regen",
        "Mana Regen", "HP Reserve", "End Reserve", "Mana Reserve", "Duration", Complexity, MinRank,
    ];
}
