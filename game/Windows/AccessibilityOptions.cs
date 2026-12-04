using System.Collections.Generic;
using System.Linq;
using TheLastGate.Assets;

namespace TheLastGate.Windows;

public enum AccessibilityOption
{
    ObviousHoleTraps,
    PlainInfravision,
    GemLabels,
}

public sealed record AccessibilityRow(AccessibilityOption Option, string Label, string SettingKey)
{
    public IReadOnlyDictionary<int, int> Sprites { get; init; } = new Dictionary<int, int>();
}

public static class AccessibilityOptions
{
    private const int HiddenHoleTrap = 16859;
    private const int ObviousHoleTrap = SpriteNumbers.FirstClientOnly;
    private const int FirstLabelledGem = SpriteNumbers.FirstClientOnly + 200;

    private static readonly (int First, int Count)[] GemSpriteRuns =
    [
        (420, 30),
        (3845, 16),
        (5866, 2),
    ];

    public static IReadOnlyList<AccessibilityRow> Rows { get; } =
    [
        new(AccessibilityOption.ObviousHoleTraps, "More obvious hole traps.", "obvious_hole_traps")
        {
            Sprites = new Dictionary<int, int> { [HiddenHoleTrap] = ObviousHoleTrap },
        },
        new(
            AccessibilityOption.PlainInfravision,
            "Draw infravision in normal colours instead of red.",
            "plain_infravision"),
        new(AccessibilityOption.GemLabels, "Gems show name abbreviation.", "gem_labels")
        {
            Sprites = LabelledGems(),
        },
    ];

    public static IReadOnlyDictionary<int, int> SpritesFor(IEnumerable<AccessibilityOption> switchedOn)
    {
        var sprites = new Dictionary<int, int>();
        foreach (var option in switchedOn)
        {
            foreach (var (shown, drawn) in Rows.Single(row => row.Option == option).Sprites)
            {
                sprites[shown] = drawn;
            }
        }

        return sprites;
    }

    private static Dictionary<int, int> LabelledGems()
    {
        var gems = GemSpriteRuns.SelectMany(run => Enumerable.Range(run.First, run.Count));
        return gems.Select((gem, index) => (gem, index))
            .ToDictionary(pair => pair.gem, pair => FirstLabelledGem + pair.index);
    }
}
