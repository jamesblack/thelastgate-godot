using System.Security.Cryptography;
using System.Text;
using TheLastGate.Items.Seen;

namespace TheLastGate.Tests;

public class SeenItemKeyTests
{
    private static readonly DateTimeOffset Morning = new(2026, 12, 5, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Evening = new(2026, 12, 5, 21, 0, 0, TimeSpan.Zero);

    private static readonly SeenItem Sword = new(
        "",
        "Titanium Sword",
        true,
        "A sword.",
        [new SeenStat("Weapon Value", "Plain", 30, 30, null, "")],
        [],
        [],
        ["CanWhetstone"],
        [],
        Morning,
        Morning);

    [Fact]
    public void For_SameContent_GivesTheSameKey()
    {
        var later = Sword with { Blessings = ["Gorn"], FirstSeen = Evening, LastSeen = Evening, Sprite = 1234 };

        Assert.Equal(SeenItemKey.For(Sword), SeenItemKey.For(later));
    }

    [Fact]
    public void For_LeavesOutTheNameParts()
    {
        var split = Sword with { Prefix = "Godly", BaseName = "Titanium Sword", Suffix = "of Nothing" };

        Assert.Equal(SeenItemKey.For(Sword), SeenItemKey.For(split));
    }

    [Fact]
    public void For_IsLowercaseHexSha256OfTheCanonicalString()
    {
        const string canonical =
            "Titanium Sword\u001dA sword.\u001dWeapon Value\u001fPlain\u001f30\u001f30\u001f\u001f\u001d\u001d\u001dCanWhetstone";

        Assert.Equal(Sha256(canonical), SeenItemKey.For(Sword));
    }

    [Fact]
    public void For_DiffersWhenAStatDiffers()
    {
        var stronger = Sword with { Stats = [new SeenStat("Weapon Value", "Plain", 32, 32, null, "")] };

        Assert.NotEqual(SeenItemKey.For(Sword), SeenItemKey.For(stronger));
    }

    [Fact]
    public void For_Placeholder_HashesTheNameAlone()
    {
        var placeholder = Sword with { StatsKnown = false, Description = "", Stats = [], CanBe = [] };

        Assert.Equal(Sha256("Titanium Sword"), SeenItemKey.For(placeholder));
    }

    private static string Sha256(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
}
