using Godot;
using TheLastGate.Hud;

namespace TheLastGate.Procedural;

public static class ButtonFill
{
    public static ProceduralFill For(bool disabled, Color shade) =>
        disabled ? ProceduralFill.ButtonDisabled
        : shade == ClickArea.Held ? ProceduralFill.ButtonHeld
        : shade == ClickArea.Hovered ? ProceduralFill.ButtonHovered
        : ProceduralFill.Button;
}
