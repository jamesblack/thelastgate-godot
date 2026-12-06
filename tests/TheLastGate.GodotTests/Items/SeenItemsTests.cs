using System.Text;
using System.Text.Json.Nodes;
using GdUnit4;
using TheLastGate.Items;
using TheLastGate.Items.Seen;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Items;

[TestSuite]
public class SeenItemsTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.FromHours(-6));
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 30, 15, TimeSpan.Zero);

    private static readonly SeenItem Sword = new(
        "sword-key",
        "Titanium Sword",
        true,
        "A sword made of titanium.",
        [
            new SeenStat("Strength", "Plain", 2, 4, 30, ""),
            new SeenStat("Min. Rank", "Rank", 5, 0, null, "Sergeant"),
        ],
        ["Glows faintly."],
        ["Once more.", "Twice more."],
        ["CanWhetstone", "CanSoulstone"],
        ["Gorn", "Kwai"],
        Morning,
        Evening,
        1234);

    private static readonly SeenItem Placeholder = new(
        "axe-key",
        "Titanium Axe",
        false,
        "",
        [],
        [],
        [],
        [],
        ["Skua"],
        Evening,
        Evening);

    [TestCase]
    public void ToBytes_ThenFromBytes_KeepsEveryField()
    {
        var saved = With(Sword, Placeholder);

        var loaded = SeenItems.FromBytes(saved.ToBytes());

        AssertThat(loaded).IsNotNull();
        var items = loaded!.Log.Items;
        AssertThat(items.Count).IsEqual(2);
        AssertSame(Placeholder, items[0]);
        AssertSame(Sword, items[1]);
    }

    [TestCase]
    public void FromBytes_OtherVersion_IsNull()
    {
        var otherVersion = Encoding.UTF8.GetBytes("{\"version\":2,\"data\":{\"items\":[]}}");

        AssertThat(SeenItems.FromBytes(otherVersion)).IsNull();
    }

    [TestCase]
    public void FromBytes_NotJson_IsNull()
    {
        AssertThat(SeenItems.FromBytes(Encoding.UTF8.GetBytes("not json"))).IsNull();
    }

    [TestCase]
    public void FromBytes_AnItemWithoutASprite_LoadsWithNone()
    {
        var loaded = SeenItems.FromBytes(Bytes(ItemsJson(Sword, "sprite")));

        AssertThat(loaded).IsNotNull();
        AssertThat(loaded!.Log.Items[0].Sprite).IsNull();
    }

    [TestCase]
    public void ToBytes_ThenFromBytes_KeepsTheNameParts()
    {
        var generated = Sword with { Key = "generated-key", Name = "Bear's Damascus Dual-Sword of Braveness" };

        var loaded = SeenItems.FromBytes(With(generated).ToBytes())!.Log.Items[0];

        AssertThat(loaded.Prefix).IsEqual("Bear's");
        AssertThat(loaded.BaseName).IsEqual("Damascus Dual-Sword");
        AssertThat(loaded.Suffix).IsEqual("of Braveness");
    }

    [TestCase]
    public void FromBytes_AnItemSavedWithoutNameParts_SplitsItsName()
    {
        var generated = Sword with { Key = "generated-key", Name = "Bear's Damascus Dual-Sword of Braveness" };
        var json = ItemsJson(generated, "prefix", "baseName", "suffix");

        var loaded = SeenItems.FromBytes(Bytes(json))!.Log.Items[0];

        AssertThat(loaded.Prefix).IsEqual("Bear's");
        AssertThat(loaded.BaseName).IsEqual("Damascus Dual-Sword");
        AssertThat(loaded.Suffix).IsEqual("of Braveness");
        AssertThat(loaded.Key).IsEqual("generated-key");
    }

    [TestCase]
    public void FromBytes_ANullItem_IsNull()
    {
        AssertThat(SeenItems.FromBytes(Bytes("{\"version\":1,\"data\":{\"items\":[null]}}"))).IsNull();
    }

    [TestCase]
    public void FromBytes_AnItemWithoutAKey_IsNull()
    {
        AssertThat(SeenItems.FromBytes(Bytes(ItemsJson(Sword, "key")))).IsNull();
    }

    [TestCase]
    public void FromBytes_AnItemWithoutBlessings_IsNull()
    {
        AssertThat(SeenItems.FromBytes(Bytes(ItemsJson(Sword, "blessings")))).IsNull();
    }

    [TestCase]
    public void FromBytes_AStatWithoutAName_IsNull()
    {
        var json = Encoding.UTF8.GetString(With(Sword).ToBytes()).Replace("\"name\":\"Strength\",", "");

        AssertThat(SeenItems.FromBytes(Bytes(json))).IsNull();
    }

    [TestCase]
    public void ToBytes_IsTheSameForTheSameLog()
    {
        AssertThat(With(Sword, Placeholder).ToBytes()).IsEqual(With(Placeholder, Sword).ToBytes());
    }

    [TestCase]
    public void Changed_FollowsTheLog()
    {
        var file = SeenItems.Empty();
        AssertThat(file.Changed).IsFalse();

        file.Log.Record(
            new ItemDetails
            {
                Name = "Titanium Sword",
                Stats = [new ItemStat("Weapon Value", ItemStatKind.Plain, 30, 30)],
            },
            [],
            1234,
            Morning);
        AssertThat(file.Changed).IsTrue();

        file.ClearChanged();
        AssertThat(file.Changed).IsFalse();
    }

    private static SeenItems With(params SeenItem[] items) => new(new SeenItemLog(items));

    private static byte[] Bytes(string json) => Encoding.UTF8.GetBytes(json);

    private static string ItemsJson(SeenItem item, params string[] droppedFields)
    {
        var document = JsonNode.Parse(With(item).ToBytes())!;
        var saved = document["data"]!["items"]![0]!.AsObject();
        foreach (var field in droppedFields)
        {
            AssertThat(saved.Remove(field)).IsTrue();
        }

        return document.ToJsonString();
    }

    private static void AssertSame(SeenItem expected, SeenItem actual)
    {
        AssertThat(actual.Key).IsEqual(expected.Key);
        AssertThat(actual.Name).IsEqual(expected.Name);
        AssertThat(actual.StatsKnown).IsEqual(expected.StatsKnown);
        AssertThat(actual.Description).IsEqual(expected.Description);
        AssertThat(actual.Stats).ContainsExactly(expected.Stats);
        AssertThat(actual.Effects).ContainsExactly(expected.Effects);
        AssertThat(actual.OtherLines).ContainsExactly(expected.OtherLines);
        AssertThat(actual.CanBe).ContainsExactly(expected.CanBe);
        AssertThat(actual.Blessings).ContainsExactly(expected.Blessings);
        AssertThat(actual.FirstSeen).IsEqual(expected.FirstSeen);
        AssertThat(actual.FirstSeen.Offset).IsEqual(expected.FirstSeen.Offset);
        AssertThat(actual.LastSeen).IsEqual(expected.LastSeen);
        AssertThat(actual.Sprite == expected.Sprite).IsTrue();
    }
}
