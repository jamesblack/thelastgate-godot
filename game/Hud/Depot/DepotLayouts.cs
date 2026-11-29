using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TheLastGate.Characters;
using TheLastGate.Saves;

namespace TheLastGate.Hud.Depot;

public sealed class DepotLayouts : IServerData<DepotLayouts>
{
    private readonly Dictionary<Season, DepotLayout> bySeason = [];
    public static string FilePrefix => "TLGDepotLayout_";

    public static DepotLayouts Empty() => new();

    public static DepotLayouts? FromBytes(ReadOnlySpan<byte> bytes) =>
        DepotLayoutStore.Load(Encoding.UTF8.GetString(bytes));

    public byte[] ToBytes() => Encoding.UTF8.GetBytes(DepotLayoutStore.Save(this));

    public bool Changed => bySeason.Values.Any(layout => layout.Changed);

    public void ClearChanged()
    {
        foreach (var layout in bySeason.Values)
        {
            layout.Changed = false;
        }
    }

    public DepotLayout For(Season season)
    {
        if (!bySeason.TryGetValue(season, out var layout))
        {
            layout = new DepotLayout();
            bySeason[season] = layout;
        }

        return layout;
    }

    public void Set(Season season, DepotLayout layout) => bySeason[season] = layout;
}
