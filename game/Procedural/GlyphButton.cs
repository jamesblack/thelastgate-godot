using System;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.World;

namespace TheLastGate.Procedural;

[Tool]
public partial class GlyphButton : ProceduralPanel
{
    private bool disabled;
    private string glyph = "+";
    private Color shade = Colors.White;

    [Export]
    public bool Disabled
    {
        get => disabled;
        set
        {
            if (value == disabled)
            {
                return;
            }

            disabled = value;
            ShowState();
        }
    }

    [Export]
    public string Glyph
    {
        get => glyph;
        set
        {
            glyph = value;
            if (GetNodeOrNull<Label>("%Glyph") is { } label)
            {
                label.Text = value;
            }
        }
    }

    public event Action? Pressed;

    // ClickArea is not a tool script, so in the editor the click area is a plain Control and there is nothing to follow.
    public override void _Ready()
    {
        Glyph = glyph;
        ShowState();
        if (GetNode("Click") is not ClickArea click)
        {
            return;
        }

        click.ShadeChanged += newShade =>
        {
            shade = newShade;
            if (!disabled)
            {
                ShowState();
            }
        };
        click.Released += button =>
        {
            if (button == MapButton.Left && !disabled)
            {
                Pressed?.Invoke();
            }
        };
    }

    private void ShowState()
    {
        Fill = ButtonFill.For(disabled, shade);
        if (GetNodeOrNull<HudLabel>("%Glyph") is { } label)
        {
            label.Colour = disabled ? TextColour.Dim : TextColour.White;
        }
    }
}
