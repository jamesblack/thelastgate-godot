using System;
using TheLastGate.Assets;
using TheLastGate.Net;
using TheLastGate.Saves;
using TheLastGate.State;
using TheLastGate.World;

namespace TheLastGate.Map;

// Owns the explored map for one server: loads it, records the view into it, and saves it every five minutes and when
// the game ends, as the current client does.
public sealed class ExploredMapKeeper
{
    private static readonly TimeSpan SaveEvery = TimeSpan.FromMinutes(5);

    private readonly ServerFile<ExploredMap> file;
    private TimeSpan sinceSave;

    public ExploredMapKeeper(ServerAddress server)
    {
        file = new ServerFile<ExploredMap>(server);
        Recorder = new ExploredMapRecorder(file.Data);
    }

    public ExploredMapRecorder Recorder { get; }

    // Forgets every area explored on the server, by every character; the notes are kept.
    public static bool ClearSaved(ServerAddress server) => ServerFile<ExploredMap>.WriteEmpty(server);

    public void See(WorldMap view, MapFrames frames, SpriteLoader sprites)
    {
        for (var tileIndex = 0; tileIndex < WorldMap.TileCount; tileIndex++)
        {
            ref readonly var tile = ref view.Tiles[tileIndex];
            if (ExploredMapRecorder.SpriteToAverage(tile.Flags, tile.BackgroundSprite, frames.ItemSprite(tileIndex)) is
                { } sprite)
            {
                Recorder.See(tile.X, tile.Y, sprites.AverageColour(sprite));
            }
        }
    }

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
