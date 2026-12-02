using Godot;

namespace TheLastGate.Procedural;

[Tool]
public partial class ProceduralTooltip : ProceduralPanel
{
    private const string ScenePath = "res://Procedural/tooltip.tscn";

    private string text = "";

    [Export(PropertyHint.MultilineText)]
    public string Text
    {
        get => text;
        set
        {
            text = value;
            ShowText();
        }
    }

    public static ProceduralTooltip Make(string text)
    {
        var tooltip = GD.Load<PackedScene>(ScenePath).Instantiate<ProceduralTooltip>();
        tooltip.Text = text;
        return tooltip;
    }

    public override void _Ready() => ShowText();

    // An empty text leaves the label's own placeholder, which the tooltip's own scene shows in the editor.
    private void ShowText()
    {
        if (text != "" && GetNodeOrNull<Label>("Text") is { } label)
        {
            label.Text = text;
        }
    }
}
