using GdUnit4;
using Godot;
using TheLastGate.Config;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Config;

[TestSuite]
public class WindowSizeKeeperTests
{
    private static readonly Vector2I Screen = new(1920, 1040);

    [TestCase]
    public void ASizeThatFits_IsKept() =>
        AssertThat(WindowSizeKeeper.Fit(new Vector2I(1600, 900), Screen)).IsEqual(new Vector2I(1600, 900));

    [TestCase]
    public void ASizeLargerThanTheScreen_ShrinksToIt() =>
        AssertThat(WindowSizeKeeper.Fit(new Vector2I(2560, 1440), Screen)).IsEqual(Screen);

    [TestCase]
    public void ATinySize_GrowsToTheSmallestSize() =>
        AssertThat(WindowSizeKeeper.Fit(new Vector2I(100, 50), Screen)).IsEqual(new Vector2I(640, 360));

    [TestCase]
    public void AScreenSmallerThanTheSmallestSize_StillLimitsIt() =>
        AssertThat(WindowSizeKeeper.Fit(new Vector2I(100, 50), new Vector2I(600, 300)))
            .IsEqual(new Vector2I(600, 300));
}
