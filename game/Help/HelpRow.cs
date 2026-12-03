using Godot;
using TheLastGate.Hud;

namespace TheLastGate.Help;

[Tool]
public partial class HelpRow : HBoxContainer
{
    private string effect = "10% more total Armor Value.";
    private int spriteNumber = 5657;
    private string title = "Sapphire + Ruby";

    [Export]
    public int SpriteNumber
    {
        get => spriteNumber;
        set
        {
            spriteNumber = value;
            ShowRow();
        }
    }

    [Export]
    public string Title
    {
        get => title;
        set
        {
            title = value;
            ShowRow();
        }
    }

    [Export(PropertyHint.MultilineText)]
    public string Effect
    {
        get => effect;
        set
        {
            effect = value;
            ShowRow();
        }
    }

    public override void _Ready() => ShowRow();

    private void ShowRow()
    {
        if (!IsNodeReady())
        {
            return;
        }

        GetNode<ArchiveSprite>("%Icon").SpriteNumber = spriteNumber;
        GetNode<Label>("%Title").Text = title;
        GetNode<Label>("%Effect").Text = effect;
    }
}
