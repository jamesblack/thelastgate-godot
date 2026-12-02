using Godot;

namespace TheLastGate.Procedural;

[Tool]
public partial class SliderRow : SettingsRow
{
    private double maxValue = 100;
    private double minValue;
    private double step = 5;

    [Export]
    public double MinValue
    {
        get => minValue;
        set
        {
            minValue = value;
            ShowRange();
        }
    }

    [Export]
    public double MaxValue
    {
        get => maxValue;
        set
        {
            maxValue = value;
            ShowRange();
        }
    }

    [Export]
    public double Step
    {
        get => step;
        set
        {
            step = value;
            ShowRange();
        }
    }

    public override void _Ready()
    {
        base._Ready();
        ShowRange();
    }

    private void ShowRange()
    {
        if (GetNodeOrNull<Range>("Line/Slider") is not { } slider)
        {
            return;
        }

        slider.MinValue = minValue;
        slider.MaxValue = maxValue;
        slider.Step = step;
    }
}
