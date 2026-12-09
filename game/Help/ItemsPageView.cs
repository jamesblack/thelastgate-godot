using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.Items;
using TheLastGate.Items.Catalogue;
using TheLastGate.Items.Seen;
using TheLastGate.Procedural;
using Timer = Godot.Timer;

namespace TheLastGate.Help;

public partial class ItemsPageView : VBoxContainer
{
    private const string ButtonScenePath = "res://Procedural/text_button.tscn";
    private const string PickerScenePath = "res://Procedural/picker.tscn";
    private const string FieldScenePath = "res://Procedural/text_field.tscn";
    private const string GlyphScenePath = "res://Procedural/glyph_button.tscn";
    private const string CheckBoxScenePath = "res://Procedural/check_box.tscn";
    private const int SpriteSize = 32;
    private const int NameWidth = 180;
    private const int StatNameWidth = 150;
    private const int ValueWidth = 60;
    private const int BlessingsWidth = 100;
    private const int CanBeWidth = 90;
    private const int SeenWidth = 90;
    private const int StatSpacing = 3;
    private const int MenuRows = 10;
    private const int RowsPerPage = 20;
    private const int ListLeastHeight = 120;
    private const int ColumnGap = 16;
    private const int RowSeparation = 8;
    private const int RequiredWidth = 70;
    private const int StatsWidth = StatNameWidth + 2 * ValueWidth + RequiredWidth + 3 * RowSeparation;
    private const int FormLabelWidth = 70;
    private const float LineMiddle = 0.5f;
    private const double TypingPauseSeconds = 0.15;
    private const string CatalogueDown = "The shared catalogue isn't available right now.";
    private static readonly StyleBoxFlat StripeStyle = new() { BgColor = new Color(1, 1, 1, 0.05f) };
    private readonly Dictionary<string, int> chosenVersions = [];

    private readonly List<(ProceduralPicker Stat, LineEdit Least, LineEdit Most, Control Row)> statFilters = [];

    private IItemCatalogue? catalogue;
    private int catalogueAnswered;
    private HudLabel catalogueNote = null!;
    private ProceduralButton descending = null!;
    private ProceduralCheckBox enchantable = null!;
    private VBoxContainer filterRows = null!;
    private VBoxContainer form = null!;
    private ProceduralButton formToggle = null!;
    private PageRows found = new([], 0, 0, null);
    private int generation;
    private IReadOnlyList<SeenItem> items = [];
    private HashSet<string> localKeys = [];
    private GlyphButton nextPage = null!;
    private bool outOfDate;
    private int pageIndex;
    private HudLabel pageLabel = null!;
    private HBoxContainer pager = null!;
    private GlyphButton previousPage = null!;
    private VBoxContainer rows = null!;
    private ScrollContainer scroll = null!;
    private CancellationTokenSource? searching;
    private CatalogueSearch? shared;
    private HudLabel sharingLine = null!;
    private string? sharingStatus;
    private IReadOnlyList<string> shownRowKeys = [];
    private string? shownSortedStat;
    private ProceduralPicker sortPicker = null!;
    private ProceduralCheckBox soulstoneable = null!;
    private HudLabel summary = null!;
    private LineEdit textField = null!;
    private Timer typingPause = null!;

    public IItemCatalogue? Catalogue
    {
        get => catalogue;
        set
        {
            catalogue = value;
            shared = null;
            if (IsNodeReady())
            {
                Refresh();
            }
        }
    }

    public string? SharingStatus
    {
        get => sharingStatus;
        set
        {
            sharingStatus = value;
            if (IsNodeReady())
            {
                ShowSharingStatus();
            }
        }
    }

    public override void _Ready()
    {
        AddThemeConstantOverride("separation", 6);
        SizeFlagsVertical = SizeFlags.ExpandFill;

        var top = new HBoxContainer();
        top.AddThemeConstantOverride("separation", 10);
        formToggle = Button("Search");
        formToggle.Arrow = ArrowDirection.Down;
        formToggle.Pressed += () => ShowForm(!form.Visible);
        summary = Label("", TextColour.Grey);
        summary.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        catalogueNote = Label("", TextColour.Grey);
        catalogueNote.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        top.AddChild(formToggle);
        top.AddChild(summary);
        top.AddChild(catalogueNote);
        AddChild(top);

        sharingLine = Label("", TextColour.Grey);
        AddChild(sharingLine);
        ShowSharingStatus();

        typingPause = new Timer { OneShot = true, WaitTime = TypingPauseSeconds };
        typingPause.Timeout += Refresh;
        AddChild(typingPause);

        form = new VBoxContainer();
        form.AddThemeConstantOverride("separation", 4);
        AddChild(form);

        textField = Field("Name", 260);
        textField.TextChanged += _ => typingPause.Start();
        form.AddChild(Row(FormLabel("Name"), textField));

        sortPicker = GD.Load<PackedScene>(PickerScenePath).Instantiate<ProceduralPicker>();
        sortPicker.CustomMinimumSize = new Vector2(180, 0);
        sortPicker.Menu.MaxVisibleRows = MenuRows;
        sortPicker.SetChoices(ItemQuery.SortChoices);
        sortPicker.Select(0);
        sortPicker.ItemChosen += index =>
        {
            sortPicker.Select(index);
            Refresh();
        };
        descending = Button("Descending");
        descending.Pressed += () =>
        {
            descending.On = !descending.On;
            Refresh();
        };
        form.AddChild(Row(FormLabel("Sort by"), sortPicker, descending));

        enchantable = CheckBox("Can be enchanted");
        soulstoneable = CheckBox("Can be soulstoned");
        form.AddChild(Row(FormLabel("Only"), enchantable, soulstoneable));

        filterRows = new VBoxContainer();
        filterRows.AddThemeConstantOverride("separation", 4);
        form.AddChild(filterRows);
        var addFilter = Button("Add stat filter");
        addFilter.Pressed += AddStatFilter;
        form.AddChild(Row(FormLabel(""), addFilter));

        AddChild(Header());

        scroll = new ScrollContainer
        {
            SizeFlagsVertical = SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            CustomMinimumSize = new Vector2(0, ListLeastHeight),
        };
        rows = new VBoxContainer();
        rows.AddThemeConstantOverride("separation", 4);
        rows.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(rows);
        AddChild(scroll);
        ProceduralScrollBar.StyleScrollContainer(scroll);

        previousPage = Glyph("<", true, () => ShowPage(pageIndex - 1));
        nextPage = Glyph(">", true, () => ShowPage(pageIndex + 1));
        pageLabel = Label("", TextColour.Grey);
        pageLabel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        pager = Row(previousPage, pageLabel, nextPage);
        pager.Visible = false;
        AddChild(pager);

        VisibilityChanged += () =>
        {
            if (outOfDate)
            {
                Refresh();
            }
        };

        ShowForm(false);
        WindowOverlays.Lift(this);
    }

    public override void _ExitTree() => StopSearching();

    public void ShowItems(IReadOnlyList<SeenItem> seen)
    {
        items = seen;
        localKeys = seen.Select(item => item.Key).ToHashSet();
        shownRowKeys = [];
        Refresh();
    }

    private void ShowSharingStatus()
    {
        sharingLine.Text = sharingStatus ?? "";
        sharingLine.Visible = sharingStatus != null;
    }

    private void ShowForm(bool shown)
    {
        form.Visible = shown;
        formToggle.Arrow = shown ? ArrowDirection.Up : ArrowDirection.Down;
    }

    private void AddStatFilter()
    {
        var stat = GD.Load<PackedScene>(PickerScenePath).Instantiate<ProceduralPicker>();
        stat.CustomMinimumSize = new Vector2(180, 0);
        stat.Menu.MaxVisibleRows = MenuRows;
        var least = Field("min", 60);
        var most = Field("max", 60);
        var remove = Button("Remove");
        var row = Row(FormLabel("Stat"), stat, least, most, remove);
        filterRows.AddChild(row);
        stat.SetChoices(ItemStatNames.All);
        stat.Select(0);
        stat.ItemChosen += index =>
        {
            stat.Select(index);
            Refresh();
        };
        least.TextChanged += _ => typingPause.Start();
        most.TextChanged += _ => typingPause.Start();
        var entry = (stat, least, most, (Control)row);
        remove.Pressed += () =>
        {
            statFilters.Remove(entry);
            stat.Menu.QueueFree();
            row.QueueFree();
            Refresh();
        };
        statFilters.Add(entry);
        WindowOverlays.Lift(this);
        Refresh();
    }

    private void Refresh()
    {
        generation++;
        StopSearching();
        outOfDate = !IsVisibleInTree();
        if (outOfDate)
        {
            return;
        }

        ArrangeOffTheMainThread();
        SearchCatalogue();
    }

    // Every change starts a new generation, and an answer for an older one is dropped. The local answer uses the last
    // search's shared rows, so it is dropped too once this generation's catalogue answer has been shown.
    private async void ArrangeOffTheMainThread()
    {
        var started = generation;
        var local = items;
        var sharedRows = shared?.Rows ?? [];
        var query = Query();
        var page = await Task.Run(() => Arrange(local, sharedRows, query));
        if (started == generation && catalogueAnswered != started && IsInsideTree())
        {
            ShowRows(page);
        }
    }

    // Even the start of a request can block (Windows looks up the system proxy before the first await), so the whole
    // search runs on a worker thread.
    private async void SearchCatalogue()
    {
        if (catalogue is not { } searched)
        {
            return;
        }

        var started = generation;
        var search = new CancellationTokenSource();
        searching = search;
        var token = search.Token;
        var local = items;
        var query = Query();
        try
        {
            var (result, page) = await Task.Run(
                async () =>
                {
                    var found = await searched
                        .Search(query.Filter, query.SortBy, query.Descending, token)
                        .ConfigureAwait(false);
                    return (found, Arrange(local, found.Rows, query));
                },
                token);
            if (token.IsCancellationRequested || started != generation || !IsInsideTree())
            {
                return;
            }

            shared = result;
            catalogueAnswered = started;
            ShowRows(page);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void StopSearching()
    {
        typingPause.Stop();
        searching?.Cancel();
        searching = null;
    }

    private (ItemFilter Filter, string SortBy, bool Descending) Query()
    {
        var sortBy = ItemQuery.SortChoices[sortPicker.Selected];
        var filter = new ItemFilter(
            textField.Text,
            statFilters
                .Select(each => new StatFilter(
                    ItemStatNames.All[each.Stat.Selected],
                    Number(each.Least.Text),
                    Number(each.Most.Text)))
                .ToList(),
            enchantable.Checked,
            soulstoneable.Checked);
        return (filter, sortBy, descending.On);
    }

    private static PageRows Arrange(
        IReadOnlyList<SeenItem> local,
        IReadOnlyList<CatalogueRow> sharedRows,
        (ItemFilter Filter, string SortBy, bool Descending) query)
    {
        var merged = CatalogueMerge.With(local, sharedRows);
        var shown = ItemQuery.Run(merged.Items, query.Filter, query.SortBy, query.Descending);
        return new PageRows(
            shown,
            local.Select(item => item.Name).Distinct().Count() + merged.SharedNames,
            merged.SharedNames,
            ItemStatNames.All.Contains(query.SortBy) ? query.SortBy : null);
    }

    private void ShowRows(PageRows page)
    {
        summary.Text = $"{page.Shown.Count} of {page.Known} items";
        catalogueNote.Text = catalogue == null ? "" : CatalogueText(shared, page.SharedNames);
        var shownKeys = page.Shown.Select(row => string.Join(",", row.Versions.Select(item => item.Key))).ToList();
        if (page.SortedStat == shownSortedStat && shownKeys.SequenceEqual(shownRowKeys))
        {
            return;
        }

        shownSortedStat = page.SortedStat;
        shownRowKeys = shownKeys;
        found = page;
        ShowPage(0);
    }

    private void ShowPage(int index)
    {
        var pages = Math.Max(1, (found.Shown.Count + RowsPerPage - 1) / RowsPerPage);
        pageIndex = Math.Clamp(index, 0, pages - 1);
        pager.Visible = pages > 1;
        pageLabel.Text = $"Page {pageIndex + 1} of {pages}";
        previousPage.Disabled = pageIndex == 0;
        nextPage.Disabled = pageIndex == pages - 1;
        scroll.ScrollVertical = 0;
        foreach (var child in rows.GetChildren())
        {
            rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var row in found.Shown.Skip(pageIndex * RowsPerPage).Take(RowsPerPage))
        {
            if (rows.GetChildCount() > 0)
            {
                rows.AddChild(Separator());
            }

            rows.AddChild(ItemLine(row, found.SortedStat));
        }
    }

    private static string CatalogueText(CatalogueSearch? search, int sharedNames) => search?.Status switch
    {
        null or CatalogueStatus.Cancelled => "Searching the shared catalogue...",
        CatalogueStatus.Ok when search.Total > search.Rows.Count =>
            $"{sharedNames} from the shared catalogue, and more there: narrow the search to see them.",
        CatalogueStatus.Ok => $"{sharedNames} from the shared catalogue.",
        CatalogueStatus.Unavailable or CatalogueStatus.RateLimited => CatalogueDown,
        _ => throw new UnreachableException(),
    };

    private static Control Header() =>
        Row(
            Label("", TextColour.Dim, SpriteSize),
            Label("Name", TextColour.Dim, NameWidth),
            StatRow("Stat", "Passive", "Active", "Required", TextColour.Dim),
            Gap(),
            Label("Can be", TextColour.Dim, CanBeWidth),
            Label("Blessings", TextColour.Dim, BlessingsWidth),
            Label("Last seen", TextColour.Dim, SeenWidth));

    // An item seen with different stats keeps every version; the row starts on the latest and steps back through them.
    private Control ItemLine(ItemRow row, string? sortedStat)
    {
        var holder = new MarginContainer();
        ShowVersion(holder, row, sortedStat, chosenVersions.GetValueOrDefault(row.Item.Name));
        return holder;
    }

    private void ShowVersion(Container holder, ItemRow row, string? sortedStat, int index)
    {
        index = Math.Clamp(index, 0, row.Versions.Count - 1);
        chosenVersions[row.Item.Name] = index;
        foreach (var child in holder.GetChildren())
        {
            holder.RemoveChild(child);
            child.QueueFree();
        }

        var item = row.Versions[index];
        var icon = new ArchiveSprite
        {
            CustomMinimumSize = new Vector2(SpriteSize, SpriteSize),
            StretchMode = TextureRect.StretchModeEnum.KeepCentered,
            SizeFlagsVertical = SizeFlags.ShrinkBegin,
            TrimToDrawnArea = true,
        };
        if (item.Sprite is { } sprite)
        {
            icon.SpriteNumber = sprite;
        }

        var changed = index > 0 ? ItemQuery.ChangedStats(row) : new HashSet<string>();
        holder.AddChild(
            Row(
                icon,
                NameCell(row, index, step => ShowVersion(holder, row, sortedStat, index + step)),
                StatsCell(item, sortedStat, changed),
                Gap(),
                CanBeCell(item),
                Label(string.Join(", ", item.Blessings), TextColour.Orange, BlessingsWidth),
                SeenCell(item, !localKeys.Contains(item.Key))));
    }

    private static Control SeenCell(SeenItem item, bool seenByOthers)
    {
        var cell = new VBoxContainer();
        cell.AddThemeConstantOverride("separation", StatSpacing);
        cell.AddChild(Label(Date(item.LastSeen), TextColour.White, SeenWidth));
        if (seenByOthers)
        {
            cell.AddChild(Label("by others", TextColour.Grey, SeenWidth));
        }

        return cell;
    }

    private static Control NameCell(ItemRow row, int index, Action<int> step)
    {
        var item = row.Versions[index];
        var cell = new VBoxContainer();
        cell.AddThemeConstantOverride("separation", StatSpacing);
        cell.AddChild(
            Label(
                item.BaseName ?? item.Name,
                item.StatsKnown ? TextColour.Yellow : TextColour.Grey,
                NameWidth));
        var affixes = string.Join("  ", new[] { item.Prefix, item.Suffix }.Where(part => !string.IsNullOrEmpty(part)));
        if (affixes.Length > 0)
        {
            cell.AddChild(Label(affixes, TextColour.Teal, NameWidth));
        }

        if (row.Versions.Count < 2)
        {
            return cell;
        }

        var older = Glyph("<", index == row.Versions.Count - 1, () => step(1));
        var newer = Glyph(">", index == 0, () => step(-1));
        var which = index == 0 ? "latest" : "older";
        var stepper = Row(
            older,
            Label($"{row.Versions.Count - index}/{row.Versions.Count} {which}", TextColour.Pink),
            newer);
        stepper.AddThemeConstantOverride("separation", StatSpacing * 2);
        cell.AddChild(stepper);
        return cell;
    }

    private static Control StatsCell(SeenItem item, string? sortedStat, IReadOnlySet<string> changed)
    {
        var stats = new VBoxContainer();
        stats.AddThemeConstantOverride("separation", StatSpacing);
        if (!item.StatsKnown)
        {
            stats.AddChild(StatRow("not seen plain yet", "", "", "", TextColour.Grey));
            return stats;
        }

        foreach (var effect in item.Effects)
        {
            stats.AddChild(Label(effect, TextColour.Purple, StatsWidth));
        }

        var statRows = 0;
        foreach (var stat in item.Stats.Where(stat => !IsRequirement(stat)))
        {
            var (passive, active) = Values(stat);
            stats.AddChild(
                Striped(
                    StatRow(stat.Name, passive, active, Requirement(stat), Highlight(stat, sortedStat, changed)),
                    statRows++));
        }

        foreach (var stat in item.Stats.Where(IsRequirement))
        {
            var text = stat.Kind == "Rank" ? $"{stat.Name}: {stat.RankName}" : $"{stat.Name}: {stat.Passive}";
            stats.AddChild(Striped(Label(text, Highlight(stat, sortedStat, changed), StatsWidth), statRows++));
        }

        return stats;
    }

    private static HudLabel FormLabel(string text)
    {
        var label = Label(text, TextColour.Grey, FormLabelWidth);
        label.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        return label;
    }

    private static Control Striped(Control line, int index)
    {
        var backing = new PanelContainer { MouseFilter = MouseFilterEnum.Ignore };
        backing.AddThemeStyleboxOverride("panel", index % 2 == 1 ? StripeStyle : new StyleBoxEmpty());
        backing.AddChild(line);
        return backing;
    }

    private static Control Gap() => new() { CustomMinimumSize = new Vector2(ColumnGap, 0) };

    private static GlyphButton Glyph(string glyph, bool disabled, Action pressed)
    {
        var button = GD.Load<PackedScene>(GlyphScenePath).Instantiate<GlyphButton>();
        button.Glyph = glyph;
        button.Disabled = disabled;
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        button.Pressed += pressed;
        return button;
    }

    private static string Date(DateTimeOffset time) =>
        time.ToLocalTime().ToString("MMM d HH:mm", CultureInfo.InvariantCulture);

    private static bool IsRequirement(SeenStat stat) =>
        stat.Name is ItemStatNames.Complexity or ItemStatNames.MinRank;

    private static TextColour Highlight(SeenStat stat, string? sortedStat, IReadOnlySet<string> changed) =>
        stat.Name == sortedStat ? TextColour.Lime
        : changed.Contains(stat.Name) ? TextColour.Orange
        : TextColour.White;

    // The colours the server's look_can_mod writes each line in.
    private static Control CanBeCell(SeenItem item)
    {
        var cell = new VBoxContainer();
        cell.AddThemeConstantOverride("separation", StatSpacing);
        (ItemModsPossible Mod, string Text, TextColour Colour)[] mods =
        [
            (ItemModsPossible.CanEnchant, "Enchanted", TextColour.Purple),
            (ItemModsPossible.CanSoulstone, "Soulstoned", TextColour.Blue),
            (ItemModsPossible.CanWhetstone, "Whetstoned", TextColour.Orange),
        ];
        foreach (var (mod, text, colour) in mods.Where(each => ItemQuery.CanBe(item, each.Mod)))
        {
            cell.AddChild(Label(text, colour, CanBeWidth));
        }

        if (cell.GetChildCount() == 0)
        {
            cell.AddChild(Label("-", TextColour.Grey, CanBeWidth));
        }

        return cell;
    }

    private static Control Separator()
    {
        var rule = new Control { CustomMinimumSize = new Vector2(0, 1), MouseFilter = MouseFilterEnum.Ignore };
        var line = new ProceduralLine { Width = 1, Profile = "G" };
        rule.AddChild(line);
        rule.Resized += () => line.Points = [new Vector2(0, LineMiddle), new Vector2(rule.Size.X, LineMiddle)];
        return rule;
    }

    private static Control StatRow(string name, string passive, string active, string required, TextColour colour)
    {
        var row = Row(
            Label(name, colour, StatNameWidth),
            Label(passive, colour, ValueWidth),
            Label(active, colour, ValueWidth),
            Label(required, colour, RequiredWidth));
        foreach (var value in row.GetChildren().Skip(1).Cast<Label>())
        {
            value.HorizontalAlignment = HorizontalAlignment.Right;
        }

        return row;
    }

    private static string Requirement(SeenStat stat) => stat.Required is > 0 and var required ? Whole(required) : "";

    private static (string Passive, string Active) Values(SeenStat stat) => stat.Kind switch
    {
        "Percent" => (Percent(stat.Passive), Percent(stat.Active)),
        "Rank" => ($"{stat.Passive} ({stat.RankName})", ""),
        "Regen" => (Whole(stat.Passive), $"{Whole(stat.Active)}/s"),
        "Duration" => ($"{Whole(stat.Passive)} s", ""),
        "Single" or "Soulstone" => (Whole(stat.Passive), ""),
        _ => (Whole(stat.Passive), Whole(stat.Active)),
    };

    private static string Percent(int tenths) => string.Create(CultureInfo.InvariantCulture, $"{tenths / 10.0:0.0}%");

    private static string Whole(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static int? Number(string text) =>
        int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static HBoxContainer Row(params Control[] cells)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", RowSeparation);
        foreach (var cell in cells)
        {
            row.AddChild(cell);
        }

        return row;
    }

    private static HudLabel Label(string text, TextColour colour, int width = 0) => new()
    {
        Text = text,
        Colour = colour,
        CustomMinimumSize = new Vector2(width, 0),
        AutowrapMode = width > 0 ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off,
        SizeFlagsVertical = SizeFlags.ShrinkBegin,
    };

    private static ProceduralButton Button(string caption)
    {
        var button = GD.Load<PackedScene>(ButtonScenePath).Instantiate<ProceduralButton>();
        button.Caption = caption;
        button.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        return button;
    }

    private ProceduralCheckBox CheckBox(string text)
    {
        var box = GD.Load<PackedScene>(CheckBoxScenePath).Instantiate<ProceduralCheckBox>();
        box.Text = text;
        box.Toggled += _ => Refresh();
        return box;
    }

    private static LineEdit Field(string placeholder, int width)
    {
        var field = GD.Load<PackedScene>(FieldScenePath).Instantiate<LineEdit>();
        field.PlaceholderText = placeholder;
        field.CustomMinimumSize = new Vector2(width, 0);
        return field;
    }

    private sealed record PageRows(IReadOnlyList<ItemRow> Shown, int Known, int SharedNames, string? SortedStat);
}
