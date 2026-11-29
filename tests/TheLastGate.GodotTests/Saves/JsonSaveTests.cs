using System.Text;
using GdUnit4;
using TheLastGate.Saves;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Saves;

[TestSuite]
public class JsonSaveTests
{
    [TestCase]
    public void WriteThenRead_KeepsTheModel()
    {
        var read = JsonSave.Read<Model>(JsonSave.Write(1, new Model("Zoë \"the\" Bold", 3)), 1);

        AssertThat(read).IsEqual(new Model("Zoë \"the\" Bold", 3));
    }

    [TestCase]
    public void Read_AnotherVersion_IsNull() =>
        AssertThat(JsonSave.Read<Model>(JsonSave.Write(1, new Model("a", 1)), 2)).IsNull();

    [TestCase("")]
    [TestCase("not json {")]
    [TestCase("[1]")]
    [TestCase("null")]
    [TestCase("""{"version":"x"}""")]
    [TestCase("""{"version":1}""")]
    public void Read_Garbage_IsNull(string json) =>
        AssertThat(JsonSave.Read<Model>(Encoding.UTF8.GetBytes(json), 1)).IsNull();

    public sealed record Model(string Name, int Count);
}
