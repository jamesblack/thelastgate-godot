using System;
using System.Globalization;
using Godot;
using TheLastGate.Assets;
using TheLastGate.Clock;

namespace TheLastGate.Hud;

public partial class GameClockView : Control
{
    private GameTime? shown;

    public override void _Ready() =>
        GetNode<ClickArea>("%MoonArea").TooltipFor = _ =>
            shown is { } time ? GameClockText.MoonTooltip(time, DateTime.Now, CultureInfo.CurrentCulture) : "";

    public void ShowTime(GameTime? time)
    {
        shown = time;
        ShowText(
            GetNode<HudLabel>("%TimeText"),
            time is { } now ? GameClockText.Time(now) : GameClockText.NoTime,
            TextColour.Yellow);
        ShowText(
            GetNode<HudLabel>("%MoonText"),
            time is { } today ? GameClockText.Moon(today) : GameClockText.NoMoon,
            time is { MoonInEffect: true } ? TextColour.Orange : TextColour.Yellow);
    }

    private static void ShowText(HudLabel label, string text, TextColour colour)
    {
        if (label.Text != text)
        {
            label.Text = text;
        }

        if (label.Colour != colour)
        {
            label.Colour = colour;
        }
    }
}
