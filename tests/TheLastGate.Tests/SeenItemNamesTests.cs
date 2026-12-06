using TheLastGate.Items.Seen;

namespace TheLastGate.Tests;

public class SeenItemNamesTests
{
    [Theory]
    [InlineData("Bear's Damascus Dual-Sword of Braveness", "Bear's", "Damascus Dual-Sword", "of Braveness")]
    [InlineData("Damascus Dual-Sword of Wizardry", "", "Damascus Dual-Sword", "of Wizardry")]
    [InlineData("Godly Titanium Helmet", "Godly", "Titanium Helmet", "")]
    [InlineData("Cloak of Shadows", "", "Cloak of Shadows", "")]
    [InlineData("Amulet of the True Sun", "", "Amulet of the True Sun", "")]
    [InlineData("Ursa Fortem, Damascus Dual-Sword", "Ursa", "Damascus Dual-Sword", "Fortem")]
    [InlineData("Incantator, Steel Sword", "", "Steel Sword", "Incantator")]
    [InlineData("Centurion's Damascus Dual-Sword of Brav", "Centurion's", "Damascus Dual-Sword", "of Braveness")]
    public void Split_FindsTheServersPrefixAndSuffix(string name, string prefix, string baseName, string suffix) =>
        Assert.Equal(new ItemNameParts(prefix, baseName, suffix), SeenItemNames.Split(name));
}
