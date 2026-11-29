using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TheLastGate.Characters;
using TheLastGate.Saves;

namespace TheLastGate.Hud.Depot;

public sealed class DepotDirectory
{
    private readonly IReadOnlyList<DepotCharacter> characters;
    private readonly ServerFile<DepotLayouts> file;

    public DepotDirectory(ServerFile<DepotLayouts> file, Season season, IReadOnlyList<DepotCharacter> characters)
    {
        this.file = file;
        this.characters = characters;
        Layout = file.Data.For(season);
        Layout.Sync(characters);
    }

    public DepotLayout Layout { get; }

    public string NameOf(int characterNumber) =>
        characters.Where(character => character.Number == characterNumber)
            .Select(character => character.Name)
            .FirstOrDefault()
        ?? characterNumber.ToString(CultureInfo.InvariantCulture);

    public void Save() => file.Save();
}
