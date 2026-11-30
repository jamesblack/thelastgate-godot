using GdUnit4;
using TheLastGate.Cursors;
using TheLastGate.Items;
using TheLastGate.Net;
using TheLastGate.State;
using TheLastGate.World;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Items;

[TestSuite]
public class InventoryClicksTests
{
    private const int Slot = 17;
    private const int Selected = 42;
    private const MapKeys AllKeys = MapKeys.Shift | MapKeys.Ctrl | MapKeys.Alt;

    private static readonly ItemSlot Plain = new(700, 0, 0, 0);
    private static readonly ItemSlot Empty = new(0, 0, 0, 0);

    [TestCase(MapKeys.None, InventoryAction.UseItem)]
    [TestCase(MapKeys.Shift, InventoryAction.SwapWithInventorySlot)]
    [TestCase(MapKeys.Ctrl, InventoryAction.MoveStack)]
    [TestCase(MapKeys.Alt, InventoryAction.MoveStack)]
    [TestCase(MapKeys.Shift | MapKeys.Ctrl, InventoryAction.MoveStack)]
    [TestCase(AllKeys, InventoryAction.MoveStack)]
    public void Packets_SendsTheInventoryActionForALeftClick(MapKeys keys, InventoryAction action)
    {
        AssertThat(InventoryClicks.Packets(Slot, Plain, false, MapButton.Left, keys, false, null, Selected))
            .ContainsExactly(InventoryPackets.For(action, Slot, Selected));
    }

    [TestCase]
    public void Packets_SellsIntoAnOpenShopOnAControlClick()
    {
        AssertThat(
                InventoryClicks.Packets(
                    Slot,
                    Plain,
                    false,
                    MapButton.Left,
                    MapKeys.Ctrl,
                    false,
                    new ShopSale(5, 2),
                    Selected))
            .ContainsExactly(ClientPackets.ThreeValues(ClientCommand.QuickShop, 5, Slot, 2));
    }

    [TestCase(MapKeys.None)]
    [TestCase(AllKeys)]
    public void Packets_TrashesAPlainItemWhileTheTrashKeyIsHeld(MapKeys keys)
    {
        AssertThat(InventoryClicks.Packets(Slot, Plain, false, MapButton.Left, keys, true, null, Selected))
            .ContainsExactly(
                InventoryPackets.For(InventoryAction.SwapWithInventorySlot, Slot, Selected),
                InventoryPackets.For(InventoryAction.Special, 0, Selected));
    }

    [TestCase]
    public void Packets_TrashesAWholeStack()
    {
        var scrolls = new ItemSlot(700, 0, 5, 0);

        AssertThat(InventoryClicks.Packets(Slot, scrolls, false, MapButton.Left, MapKeys.None, true, null, Selected))
            .ContainsExactly(
                InventoryPackets.For(InventoryAction.SwapWithInventorySlot, Slot, Selected),
                InventoryPackets.For(InventoryAction.Special, 0, Selected));
    }

    [TestCase(2, false)]
    [TestCase(4, false)]
    [TestCase(8, false)]
    [TestCase(0, true)]
    public void Packets_KeepsSpecialOrSwappedItemsFromTheTrash(int flags, bool holdingItem)
    {
        var item = new ItemSlot(700, 0, 0, (byte)flags);

        AssertThat(InventoryClicks.Packets(Slot, item, holdingItem, MapButton.Left, MapKeys.None, true, null, Selected))
            .IsEmpty();
    }

    [TestCase(MapKeys.None)]
    [TestCase(MapKeys.Shift)]
    public void Packets_LooksAtTheItemOnARightClick(MapKeys keys)
    {
        AssertThat(InventoryClicks.Packets(Slot, Plain, false, MapButton.Right, keys, false, null, Selected))
            .ContainsExactly(ClientPackets.ThreeValues(ClientCommand.InventoryLook, Slot, 0, Selected));
    }

    [TestCase(MapButton.Right, MapKeys.Ctrl)]
    [TestCase(MapButton.Right, MapKeys.Alt)]
    [TestCase(MapButton.None, MapKeys.None)]
    public void Packets_SendsNothingForOtherClicks(MapButton button, MapKeys keys)
    {
        AssertThat(InventoryClicks.Packets(Slot, Plain, false, button, keys, false, null, Selected)).IsEmpty();
    }

    [TestCase(true, false, MapKeys.None, false, MouseCursor.Use)]
    [TestCase(false, true, MapKeys.None, false, MouseCursor.None)]
    [TestCase(true, true, MapKeys.Shift, false, MouseCursor.Swap)]
    [TestCase(true, false, MapKeys.Shift, false, MouseCursor.Take)]
    [TestCase(false, true, MapKeys.Shift, false, MouseCursor.Drop)]
    [TestCase(false, false, MapKeys.Shift, false, MouseCursor.None)]
    [TestCase(true, true, MapKeys.Ctrl, false, MouseCursor.None)]
    [TestCase(true, false, MapKeys.Ctrl, false, MouseCursor.Take)]
    [TestCase(false, true, MapKeys.Alt, false, MouseCursor.Drop)]
    [TestCase(true, false, AllKeys, false, MouseCursor.Take)]
    [TestCase(true, false, MapKeys.None, true, MouseCursor.Trash)]
    [TestCase(true, false, AllKeys, true, MouseCursor.Trash)]
    [TestCase(true, true, MapKeys.None, true, MouseCursor.None)]
    [TestCase(false, false, MapKeys.None, true, MouseCursor.None)]
    public void Cursor_ShowsWhatALeftClickWouldDo(
        bool hasItem,
        bool holdingItem,
        MapKeys keys,
        bool trashing,
        MouseCursor cursor)
    {
        AssertThat(InventoryClicks.Cursor(hasItem ? Plain : Empty, holdingItem, keys, trashing)).IsEqual(cursor);
    }

    [TestCase]
    public void Cursor_ShowsNoTrashForAnItemThatCannotBeTrashed()
    {
        AssertThat(InventoryClicks.Cursor(new ItemSlot(700, 0, 0, 2), false, MapKeys.None, true))
            .IsEqual(MouseCursor.None);
    }
}
