using System.Collections.Generic;
using TheLastGate.Items.Seen;

namespace TheLastGate.Help;

public interface IItemSource
{
    IReadOnlyList<SeenItem> Items();
}
