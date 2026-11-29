using System.Text.Json;
using GdUnit4;
using Godot;
using TheLastGate.Net;
using TheLastGate.Planner;
using TheLastGate.Rules;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Planner;

[TestSuite]
[RequireGodotRuntime]
public sealed class PlannerFileTests
{
    private const int Port = 5555;
    private byte[]? keptOldFile;

    private ServerAddress server = null!;

    private static string OldPath => ProjectSettings.GlobalizePath("user://TLGPlanner.dat");

    private string NewPath =>
        ProjectSettings.GlobalizePath("user://" + ServerFiles.Name("TLGPlannerChoices_", server.Host, server.Port));

    [BeforeTest]
    public void UseAFreshServer()
    {
        server = new ServerAddress($"planner-{Guid.NewGuid():N}.invalid", "", Port);
        keptOldFile = File.Exists(OldPath) ? File.ReadAllBytes(OldPath) : null;
    }

    [AfterTest]
    public void PutTheOldFileBack()
    {
        File.Delete(NewPath);
        if (keptOldFile == null)
        {
            File.Delete(OldPath);
        }
        else
        {
            File.WriteAllBytes(OldPath, keptOldFile);
        }
    }

    [TestCase]
    public void TheFirstSave_KeepsEveryImportedCharacter()
    {
        var oldBytes = OldPlannerFile.Write(
            new Dictionary<uint, PlannerChoices>
            {
                [11] = new() { Weapon = CombatWeapon.Dagger },
                [22] = new() { Weapon = CombatWeapon.Staff },
                [33] = new() { Weapon = CombatWeapon.Axe },
            });
        File.WriteAllBytes(OldPath, oldBytes);

        new CharacterFile<PlannerChoices>(server, () => new CharacterId(22, "Second")).Save();

        using var saved = JsonDocument.Parse(File.ReadAllText(NewPath));
        var characters = saved.RootElement.GetProperty("characters");
        AssertThat(characters.EnumerateObject().Select(entry => entry.Name))
            .ContainsExactlyInAnyOrder("11", "22", "33");
        AssertThat(new CharacterFile<PlannerChoices>(server, () => new CharacterId(33, "")).Data.Weapon)
            .IsEqual(CombatWeapon.Axe);
        AssertThat(File.ReadAllBytes(OldPath)).IsEqual(oldBytes);
    }

    [TestCase]
    public void ItsImport_IsTheOldPlannerFile() =>
        AssertThat(PlannerChoices.ImportPaths(server)).ContainsExactly(OldPath);
}
