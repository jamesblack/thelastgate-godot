using GdUnit4;
using TheLastGate.Items;
using TheLastGate.State;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.World;

[TestSuite]
public class ShiftGearSwapTests
{
    private const uint Ratling = Kindred.Lycanthrope;
    private const uint Greenling = Kindred.Lycanthrope | Kindred.Shifted;

    private readonly List<byte[]> sent = [];
    private ShiftGearSwap helper = null!;

    [BeforeTest]
    public void Setup()
    {
        sent.Clear();
        helper = new ShiftGearSwap { Enabled = true, Send = sent.Add };
    }

    [TestCase(Ratling, Greenling)]
    [TestCase(Greenling, Ratling)]
    public void EndOfTick_SwapsTheGearSetWhenTheFormChanges(uint before, uint after)
    {
        helper.EndOfTick(before);
        helper.EndOfTick(after);

        AssertThat(sent).ContainsExactly(EquipmentClicks.SwapSet(0));
    }

    [TestCase]
    public void EndOfTick_SwapsNothingWhileTheFormStaysTheSame()
    {
        helper.EndOfTick(Greenling);
        helper.EndOfTick(Greenling);

        AssertThat(sent).IsEmpty();
    }

    [TestCase]
    public void EndOfTick_SwapsNothingForTheFormTheCharacterLogsInWith()
    {
        helper.EndOfTick(0);
        helper.EndOfTick(Greenling);

        AssertThat(sent).IsEmpty();
    }

    [TestCase]
    public void EndOfTick_SwapsNothingWhileTheHelperIsOff()
    {
        helper.Enabled = false;
        helper.EndOfTick(Ratling);
        helper.EndOfTick(Greenling);

        AssertThat(sent).IsEmpty();
    }

    [TestCase]
    public void EndOfTick_FollowsTheFormWhileOffSoTurningItOnDoesNotSwap()
    {
        helper.Enabled = false;
        helper.EndOfTick(Ratling);
        helper.EndOfTick(Greenling);
        helper.Enabled = true;
        helper.EndOfTick(Greenling);

        AssertThat(sent).IsEmpty();
    }
}
