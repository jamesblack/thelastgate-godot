using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.Procedural;

namespace TheLastGate.Help;

[Tool]
public partial class HelpWindowView : CenterContainer
{
    private const string HeadingScenePath = "res://Procedural/ruled_heading.tscn";
    private const string RowScenePath = "res://Help/help_row.tscn";
    private const string IndexScenePath = "res://Help/help_index.tscn";

    private static readonly EnchantList[] EnchantLists = BuildEnchantLists();

    private readonly List<Control> corruptorHeadings = [];
    private readonly List<Control> tarotHeadings = [];
    private IItemCatalogue? catalogue;
    private ItemsPageView? itemsPage;
    private string? sharingStatus;

    public IItemSource? ItemSource { get; set; }

    public string? SharingStatus
    {
        get => sharingStatus;
        set
        {
            sharingStatus = value;
            if (itemsPage != null)
            {
                itemsPage.SharingStatus = value;
            }
        }
    }

    public IItemCatalogue? Catalogue
    {
        get => catalogue;
        set
        {
            catalogue = value;
            if (itemsPage != null)
            {
                itemsPage.Catalogue = value;
            }
        }
    }

    public event Action? ClosePressed;

    public override void _Ready()
    {
        var pages = GetNode<ProceduralTabs>("%Pages");
        pages.TabChosen += pages.Select;

        var enchantIndex = AddIndex("EnchantPage");
        enchantIndex.SetEntries(EnchantLists.Select(list => list.Caption));
        enchantIndex.EntryChosen += entry =>
        {
            enchantIndex.Select(entry);
            ShowEnchants(EnchantLists[entry]);
        };
        var chest = Array.FindIndex(EnchantLists, list => list.Caption == nameof(GearSlot.Chest));
        enchantIndex.Select(chest);
        ProceduralScrollBar.StyleScrollContainer(GetNode<ScrollContainer>("%EnchantScroll"));
        ShowEnchants(EnchantLists[chest]);

        ShowTarot();
        LinkIndex(
            AddIndex("TarotPage"),
            GetNode<ScrollContainer>("%TarotScroll"),
            tarotHeadings,
            HelpTopics.Tarot.Select(card => card.Name));
        ShowCorruptors();
        LinkIndex(
            AddIndex("CorruptorPage"),
            GetNode<ScrollContainer>("%CorruptorScroll"),
            corruptorHeadings,
            HelpTopics.Corruptors.Select(group => group.Title));

        itemsPage = new ItemsPageView { Visible = false, Catalogue = catalogue, SharingStatus = sharingStatus };
        GetNode<Control>("%Pages/Page").AddChild(itemsPage);

        if (!Engine.IsEditorHint())
        {
            GetNode<ClickArea>("%Close").Released += _ => ClosePressed?.Invoke();
        }
    }

    public void ShowWindow(bool shown)
    {
        Visible = shown;
        if (shown && ItemSource != null)
        {
            itemsPage?.ShowItems(ItemSource.Items());
        }
    }

    private HelpIndex AddIndex(string pageName)
    {
        var page = GetNode<Control>("%Pages/Page/" + pageName);
        var index = GD.Load<PackedScene>(IndexScenePath).Instantiate<HelpIndex>();
        page.AddChild(index);
        page.MoveChild(index, 0);
        return index;
    }

    // The headings are children of the rows box, which starts at the top of the scrolled area, so a heading's
    // position is the scroll value that puts it at the top.
    private static void LinkIndex(
        HelpIndex index,
        ScrollContainer scroll,
        List<Control> headings,
        IEnumerable<string> titles)
    {
        ProceduralScrollBar.StyleScrollContainer(scroll);
        index.SetEntries(titles);
        var bar = scroll.GetVScrollBar();
        double? jumpedTo = null;
        index.EntryChosen += entry =>
        {
            index.Select(entry);
            scroll.ScrollVertical = (int)headings[entry].Position.Y;
            jumpedTo = bar.Value;
        };
        bar.ValueChanged += value =>
        {
            // A heading near the end can't scroll to the top, so the entry clicked stays lit until the list moves on.
            if (value == jumpedTo)
            {
                return;
            }

            jumpedTo = null;
            index.Select(
                ScrollSpy.ActiveHeading(
                    headings.Select(heading => heading.Position.Y).ToArray(),
                    value,
                    bar.Page,
                    bar.MaxValue));
        };
    }

    private static EnchantList[] BuildEnchantLists() =>
    [
        .. new[] { GearSlot.Weapon, GearSlot.Helmet, GearSlot.Chest, GearSlot.Cloak, GearSlot.Gloves, GearSlot.Boots }
            .Select(SlotList),
        new("Any armor", [Shared(EnchantReach.ArmorPieces)]),
        SlotList(GearSlot.Accessory),
        new("Any", [Shared(EnchantReach.AnyGear)]),
    ];

    private static EnchantList SlotList(GearSlot slot) => new(slot.ToString(), SlotSections(slot));

    private static EnchantSection Shared(EnchantReach reach) =>
        new(ReachTitle(reach), HelpTopics.Shared(reach).ToArray());

    private static EnchantSection[] SlotSections(GearSlot slot) =>
    [
        new($"{slot} only", HelpTopics.For(slot, EnchantReach.SlotOnly).ToArray()),
        new(ReachTitle(EnchantReach.ArmorPieces), HelpTopics.For(slot, EnchantReach.ArmorPieces).ToArray()),
        new(ReachTitle(EnchantReach.AnyGear), HelpTopics.For(slot, EnchantReach.AnyGear).ToArray()),
    ];

    private void ShowEnchants(EnchantList list)
    {
        var rows = GetNode<VBoxContainer>("%EnchantRows");
        foreach (var child in rows.GetChildren())
        {
            rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var section in list.Sections.Where(section => section.Recipes.Length > 0))
        {
            rows.AddChild(Heading($"{section.Title} ({section.Recipes.Length})"));
            foreach (var recipe in section.Recipes)
            {
                rows.AddChild(Row(recipe.TalismanSprite, $"{recipe.FirstGem} + {recipe.SecondGem}", recipe.Effect));
            }
        }

        rows.AddChild(Note("Numbers are for one-handed gear; two-handed weapons get double."));
        GetNode<ScrollContainer>("%EnchantScroll").ScrollVertical = 0;
    }

    private void ShowTarot()
    {
        var rows = GetNode<VBoxContainer>("%TarotRows");
        foreach (var card in HelpTopics.Tarot)
        {
            var heading = Heading(card.Name);
            tarotHeadings.Add(heading);
            rows.AddChild(heading);
            rows.AddChild(Row(card.UprightSprite, "Upright", card.Upright));
            rows.AddChild(Row(card.ReversedSprite, "Reversed", card.Reversed));
        }
    }

    private void ShowCorruptors()
    {
        var rows = GetNode<VBoxContainer>("%CorruptorRows");
        foreach (var group in HelpTopics.Corruptors)
        {
            var heading = Heading($"{group.Title} ({group.Corruptors.Count})");
            corruptorHeadings.Add(heading);
            rows.AddChild(heading);
            foreach (var corruptor in group.Corruptors)
            {
                rows.AddChild(Row(corruptor.Sprite, corruptor.Name, corruptor.Effect));
            }
        }
    }

    private static string ReachTitle(EnchantReach reach) => reach switch
    {
        EnchantReach.ArmorPieces => "Any armor piece",
        EnchantReach.AnyGear => "Any gear",
        EnchantReach.SlotOnly => throw new UnreachableException(),
        _ => throw new UnreachableException(),
    };

    private static Control Heading(string text)
    {
        var heading = GD.Load<PackedScene>(HeadingScenePath).Instantiate<RuledHeading>();
        heading.Text = text;
        return heading;
    }

    private static Control Note(string text) =>
        new HudLabel { Text = text, Colour = TextColour.Dim, AutowrapMode = TextServer.AutowrapMode.WordSmart };

    private static Control Row(int sprite, string title, string effect)
    {
        var row = GD.Load<PackedScene>(RowScenePath).Instantiate<HelpRow>();
        row.SpriteNumber = sprite;
        row.Title = title;
        row.Effect = effect;
        return row;
    }

    private sealed record EnchantSection(string Title, EnchantRecipe[] Recipes);

    private sealed record EnchantList(string Caption, EnchantSection[] Sections);
}
