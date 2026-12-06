using System;
using TheLastGate.Items;
using TheLastGate.State;

namespace TheLastGate.World;

// The server flips the shifted bit only when a shift goes through, so a failed or exhausted cast swaps nothing.
public sealed class ShiftGearSwap
{
    private bool? wasShifted;

    public bool Enabled { get; set; }

    public Action<byte[]> Send { get; set; } = _ => { };

    public void EndOfTick(uint kindred)
    {
        if ((kindred & Kindred.Lycanthrope) == 0)
        {
            wasShifted = null;
            return;
        }

        var isShifted = (kindred & Kindred.Shifted) != 0;
        if (Enabled && wasShifted is { } before && before != isShifted)
        {
            Send(EquipmentClicks.SwapSet(0));
        }

        wasShifted = isShifted;
    }
}
