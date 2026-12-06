using System;
using TheLastGate.Net;
using TheLastGate.Saves;

namespace TheLastGate.Items;

public sealed class SeenItemsKeeper(ServerAddress server)
{
    private static readonly TimeSpan SaveEvery = TimeSpan.FromMinutes(5);

    private readonly ServerFile<SeenItems> file = new(server);
    private TimeSpan sinceSave;

    public static bool ClearSaved(ServerAddress server) => ServerFile<SeenItems>.WriteEmpty(server);

    public void See(ItemLook look, int sprite, DateTimeOffset now) =>
        file.Data.Log.Record(look.Details, look.Lines, sprite, now);

    public void Advance(TimeSpan elapsed)
    {
        sinceSave += elapsed;
        if (sinceSave >= SaveEvery)
        {
            sinceSave = TimeSpan.Zero;
            Save();
        }
    }

    public void Save() => file.Save();
}
