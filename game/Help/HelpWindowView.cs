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

    private static readonly GearSlot[] Slots = Enum.GetValues<GearSlot>();

    private readonly List<Control> corruptorHeadings = [];
    private readonly List<Control> tarotHeadings = [];

    public event Action? ClosePressed;

    public override void _Ready()
    {
        var pages = GetNode<ProceduralTabs>("%Pages");
        pages.TabChosen += pages.Select;

        var enchantIndex = AddIndex("EnchantPage");
        enchantIndex.SetEntries(Slots.Select(slot => slot.ToString()));
        enchantIndex.EntryChosen += entry =>
        {
            enchantIndex.Select(entry);
            ShowSlot(Slots[entry]);
        };
        enchantIndex.Select(Array.IndexOf(Slots, GearSlot.Chest));
        ProceduralScrollBar.StyleScrollContainer(GetNode<ScrollContainer>("%EnchantScroll"));
        ShowSlot(GearSlot.Chest);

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

        if (!Engine.IsEditorHint())
        {
            GetNode<ClickArea>("%Close").Released += _ => ClosePressed?.Invoke();
        }
    }

    public void ShowWindow(bool shown) => Visible = shown;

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

    private void ShowSlot(GearSlot slot)
    {
        var rows = GetNode<VBoxContainer>("%EnchantRows");
        foreach (var child in rows.GetChildren())
        {
            rows.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var reach in Enum.GetValues<EnchantReach>())
        {
            var recipes = HelpTopics.For(slot, reach).ToArray();
            if (recipes.Length == 0)
            {
                continue;
            }

            rows.AddChild(Heading($"{ReachTitle(slot, reach)} ({recipes.Length})"));
            foreach (var recipe in recipes)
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

    private static string ReachTitle(GearSlot slot, EnchantReach reach) => reach switch
    {
        EnchantReach.SlotOnly => $"{slot} only",
        EnchantReach.ArmorPieces => "Any armor piece",
        EnchantReach.AnyGear => "Any gear",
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
}
