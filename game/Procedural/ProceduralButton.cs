using System;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Hud;
using TheLastGate.World;

namespace TheLastGate.Procedural;

[Tool]
public partial class ProceduralButton : ProceduralPanel
{
    private const int ArrowSpace = ArrowGlyph.Width + 6;

    private ArrowDirection arrow;
    private ArrowGlyph? arrowGlyph;
    private string caption = "";
    private bool disabled;
    private bool on;
    private Color shade = Colors.White;
    private bool warning;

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
            ShowOn();
        }
    }

    [Export]
    public string Caption
    {
        get => caption;
        set
        {
            caption = value;
            if (GetNodeOrNull<Label>("Label") is { } label && value.Length > 0)
            {
                label.Text = value;
            }
        }
    }

    [Export]
    public bool On
    {
        get => on;
        set
        {
            if (value == on)
            {
                return;
            }

            on = value;
            ShowOn();
        }
    }

    [Export]
    public bool Warning
    {
        get => warning;
        set
        {
            if (value == warning)
            {
                return;
            }

            warning = value;
            ShowOn();
        }
    }

    [Export]
    public ArrowDirection Arrow
    {
        get => arrow;
        set
        {
            arrow = value;
            ShowArrow();
        }
    }

    public event Action? Pressed;

    public override Vector2 _GetMinimumSize() =>
        base._GetMinimumSize() + (arrow == ArrowDirection.None ? Vector2.Zero : new Vector2(ArrowSpace, 0));

    // ClickArea is not a tool script, so in the editor the click area is a plain Control and there is nothing to follow.
    public override void _Ready()
    {
        Caption = caption;
        ShowArrow();
        ShowOn();

        if (GetNode("Click") is not ClickArea click)
        {
            return;
        }

        click.ShadeChanged += newShade =>
        {
            shade = newShade;
            if (!disabled)
            {
                ShowOn();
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

    private void ShowArrow()
    {
        if (arrow != ArrowDirection.None && arrowGlyph == null && IsInsideTree())
        {
            arrowGlyph = new ArrowGlyph { Name = "Arrow" };
            AddChild(arrowGlyph);
        }

        if (GetNodeOrNull<Label>("Label") is { } label)
        {
            label.HorizontalAlignment = arrow == ArrowDirection.None
                ? HorizontalAlignment.Center
                : HorizontalAlignment.Left;
        }

        if (arrowGlyph != null)
        {
            arrowGlyph.Direction = arrow;
            arrowGlyph.Visible = arrow != ArrowDirection.None;
            ShowOn();
        }

        UpdateMinimumSize();
    }

    private void ShowOn()
    {
        Fill = on ? ProceduralFill.Selected : ButtonFill.For(disabled, shade);
        var text = disabled ? TextColour.Dim
            : on ? TextColour.Yellow
            : warning ? TextColour.Red
            : TextColour.White;
        if (GetNodeOrNull<HudLabel>("Label") is { } label)
        {
            label.Colour = text;
        }

        if (arrowGlyph != null)
        {
            arrowGlyph.Colour = text;
        }
    }
}
