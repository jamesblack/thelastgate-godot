using System.Diagnostics;
using System.Linq;
using Godot;
using TheLastGate.Assets;

namespace TheLastGate.Procedural;

public enum ArrowDirection
{
    None,
    Up,
    Down,
}

[Tool]
public partial class ArrowGlyph : Control
{
    public const int Width = 7;
    public const int Height = 4;

    private static readonly string[] DownRows = ["##...##", ".##.##.", "..###..", "...#..."];
    private static readonly string[] UpRows = [.. DownRows.Reverse()];

    private TextColour colour = TextColour.Yellow;
    private ArrowDirection direction = ArrowDirection.Down;

    public ArrowGlyph() => MouseFilter = MouseFilterEnum.Ignore;


    [Export]
    public ArrowDirection Direction
    {
        get => direction;
        set
        {
            direction = value;
            QueueRedraw();
        }
    }

    [Export]
    public TextColour Colour
    {
        get => colour;
        set
        {
            colour = value;
            QueueRedraw();
        }
    }

    // With the panels' 2-pixel padding, the default leaves 4 pixels between the arrow and the frame.
    [Export] public int RightGap { get; set; } = 2;

    public override Vector2 _GetMinimumSize() => new(Width + RightGap, Height);

    public override void _Draw()
    {
        var rows = direction switch
        {
            ArrowDirection.None => [],
            ArrowDirection.Down => DownRows,
            ArrowDirection.Up => UpRows,
            _ => throw new UnreachableException(),
        };
        var ink = HudTextTheme.Load().GetColor("font_color", HudTextTheme.CaptionVariation(colour));
        var origin = new Vector2(Size.X - RightGap - Width, Mathf.Floor((Size.Y - Height) / 2));
        for (var row = 0; row < rows.Length; row++)
        {
            for (var column = 0; column < Width; column++)
            {
                if (rows[row][column] == '#')
                {
                    DrawRect(new Rect2(origin + new Vector2(column, row), Vector2.One), ink);
                }
            }
        }
    }
}
