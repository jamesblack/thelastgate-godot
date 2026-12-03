using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using TheLastGate.Procedural;

namespace TheLastGate.Help;

[Tool]
public partial class HelpIndex : VBoxContainer
{
    private const string ButtonScenePath = "res://Procedural/text_button.tscn";

    private static readonly string[] PreviewEntries = ["Seyan'du", "Arch-Templar", "Skald"];

    private int selected = -1;

    private IEnumerable<ProceduralButton> Entries => GetChildren().OfType<ProceduralButton>();

    public event Action<int>? EntryChosen;

    public override void _Ready()
    {
        if (Engine.IsEditorHint() && !Entries.Any())
        {
            SetEntries(PreviewEntries);
        }
    }

    public void SetEntries(IEnumerable<string> titles)
    {
        foreach (var entry in Entries.ToArray())
        {
            RemoveChild(entry);
            entry.QueueFree();
        }

        var buttonScene = GD.Load<PackedScene>(ButtonScenePath);
        var index = 0;
        foreach (var title in titles)
        {
            var entry = buttonScene.Instantiate<ProceduralButton>();
            entry.Caption = title;
            var entryIndex = index++;
            entry.Pressed += () => EntryChosen?.Invoke(entryIndex);
            AddChild(entry);
        }

        selected = -1;
        Select(0);
    }

    public void Select(int index)
    {
        if (index == selected)
        {
            return;
        }

        selected = index;
        var entryIndex = 0;
        foreach (var entry in Entries)
        {
            entry.On = entryIndex++ == index;
        }
    }
}
