using GdUnit4;
using TheLastGate.Help;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Help;

[TestSuite]
public class ScrollSpyTests
{
    private const double ViewHeight = 300;
    private const double ContentHeight = 1000;
    private const double ScrollRange = ContentHeight - ViewHeight;

    private static readonly float[] HeadingTops = [0, 100, 200, 300, 400, 500, 600, 700, 800, 900];

    [TestCase(0, 0)]
    [TestCase(98, 0)]
    [TestCase(150, 1)]
    [TestCase(400, 4)]
    public void AwayFromTheEnd_TheHeadingAtTheTopIsActive(double scrolled, int active)
    {
        AssertThat(ScrollSpy.ActiveHeading(HeadingTops, scrolled, ViewHeight, ContentHeight)).IsEqual(active);
    }

    [TestCase]
    public void AtTheEnd_TheLastHeadingIsActive_ThoughItNeverReachesTheTop()
    {
        AssertThat(ScrollSpy.ActiveHeading(HeadingTops, ScrollRange, ViewHeight, ContentHeight)).IsEqual(9);
    }

    [TestCase]
    public void ScrollingDown_StepsThroughEveryHeadingInOrder()
    {
        var seen = Enumerable.Range(0, (int)ScrollRange + 1)
            .Select(scrolled => ScrollSpy.ActiveHeading(HeadingTops, scrolled, ViewHeight, ContentHeight))
            .Distinct()
            .ToList();

        AssertThat(seen).ContainsExactly(Enumerable.Range(0, HeadingTops.Length));
    }

    [TestCase]
    public void ContentThatFits_KeepsTheFirstHeading()
    {
        AssertThat(ScrollSpy.ActiveHeading(HeadingTops, 0, ContentHeight, ViewHeight)).IsEqual(0);
    }
}
