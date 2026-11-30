using GdUnit4;
using TheLastGate.Windows;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Windows;

[TestSuite]
public class CategorySearchTests
{
    private const int Places = 1;
    private const int Shops = 2;
    private const int Quests = 3;
    private const int ArmourRun = 1;
    private const int Armourer = 10;
    private const int Baker = 11;
    private const int Tavern = 12;
    private const int ShopKey = 13;

    private static readonly Dictionary<int, bool> NoToggles = [];

    [TestCase]
    public void Matches_IgnoresCaseAndSurroundingSpaces()
    {
        AssertThat(CategorySearch.Matches("Armourer", "  ARMOUR ")).IsTrue();
        AssertThat(CategorySearch.Matches("Armourer", "   ")).IsFalse();
    }

    [TestCase]
    public void AnItemMatch_ShowsItWithTheFoldersAboveItOpen()
    {
        var result = Filter(Tree(), "baker", NoToggles);

        AssertThat(Names(result)).IsEqual("Places, Shops, Baker");
        AssertThat(Opened(result)).IsEqual($"{Places}, {Shops}");
        AssertThat(Matched(result)).IsEqual($"item {Baker}");
    }

    [TestCase]
    public void AFolderAboveAMatch_ShowsOnlyTheMatchesInside()
    {
        var names = Names(Filter(Tree(), "baker", NoToggles));

        AssertThat(names).NotContains("Armourer");
        AssertThat(names).NotContains("Tavern");
    }

    [TestCase]
    public void AFolderWithNoMatchBeneath_IsHidden() =>
        AssertThat(Names(Filter(Tree(), "baker", NoToggles))).NotContains("Quests");

    [TestCase]
    public void AFolderMatchingOnlyByName_IsShownClosed()
    {
        var result = Filter(Tree(), "quest", NoToggles);

        AssertThat(Names(result)).IsEqual("Quests");
        AssertThat(Opened(result)).IsEqual("");
        AssertThat(Matched(result)).IsEqual($"category {Quests}");
    }

    [TestCase]
    public void OpeningAFolderMatchingByName_ShowsEverythingInside()
    {
        var result = Filter(Tree(), "quest", new Dictionary<int, bool> { [Quests] = true });

        AssertThat(Names(result)).IsEqual("Quests, Armour run");
        AssertThat(Matched(result)).IsEqual($"category {Quests}");
    }

    [TestCase]
    public void AMatchingFolderWithMatchesInside_IsOpenAndShowsEverything()
    {
        var result = Filter(Tree(true), "shop", NoToggles);

        AssertThat(Names(result)).IsEqual("Places, Shops, Armourer, Baker, Shop key");
        AssertThat(Matched(result)).IsEqual($"category {Shops}, item {ShopKey}");
    }

    [TestCase]
    public void ClosingAPathFolder_HidesWhatsInside()
    {
        var result = Filter(Tree(), "baker", new Dictionary<int, bool> { [Places] = false });

        AssertThat(Names(result)).IsEqual("Places");
        AssertThat(Opened(result)).IsEqual("");
    }

    [TestCase]
    public void ACategoryAndAnItemWithTheSameId_AreMatchedApart() =>
        AssertThat(Matched(Filter(Tree(), "armour", NoToggles))).IsEqual($"item {ArmourRun}, item {Armourer}");

    private static (CategorySearchResult Result, Dictionary<CategoryRow, string> Texts) Filter(
        (List<CategoryRow> Rows, Dictionary<CategoryRow, string> Texts) tree,
        string search,
        IReadOnlyDictionary<int, bool> toggled) =>
        (CategorySearch.Filter(tree.Rows, row => tree.Texts[row], search, toggled), tree.Texts);

    private static string Names((CategorySearchResult Result, Dictionary<CategoryRow, string> Texts) filtered) =>
        string.Join(", ", filtered.Result.Rows.Select(row => filtered.Texts[row]));

    private static string Opened((CategorySearchResult Result, Dictionary<CategoryRow, string> Texts) filtered) =>
        string.Join(", ", filtered.Result.Open.Order());

    private static string Matched((CategorySearchResult Result, Dictionary<CategoryRow, string> Texts) filtered) =>
        string.Join(
            ", ",
            filtered.Result.Matches
                .OrderBy(match => match.Id)
                .Select(match => $"{(match.IsCategory ? "category" : "item")} {match.Id}"));

    private static (List<CategoryRow> Rows, Dictionary<CategoryRow, string> Texts) Tree(bool withShopKey = false)
    {
        var rows = new List<CategoryRow>();
        var texts = new Dictionary<CategoryRow, string>();
        Add(new CategoryRow(Places, true, 0, 0, 0), "Places");
        Add(new CategoryRow(Shops, true, 1, Places, 0), "Shops");
        Add(new CategoryRow(Armourer, false, 2, Shops, 0), "Armourer");
        Add(new CategoryRow(Baker, false, 2, Shops, 1), "Baker");
        if (withShopKey)
        {
            Add(new CategoryRow(ShopKey, false, 2, Shops, 2), "Shop key");
        }

        Add(new CategoryRow(Tavern, false, 1, Places, 1), "Tavern");
        Add(new CategoryRow(Quests, true, 0, 0, 1), "Quests");
        Add(new CategoryRow(ArmourRun, false, 1, Quests, 0), "Armour run");
        return (rows, texts);

        void Add(CategoryRow row, string text)
        {
            rows.Add(row);
            texts[row] = text;
        }
    }
}
