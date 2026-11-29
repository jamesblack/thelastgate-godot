using System.Text;
using GdUnit4;
using TheLastGate.Notes;
using static GdUnit4.Assertions;

namespace TheLastGate.GodotTests.Notes;

[TestSuite]
public sealed class NoteJsonTests
{
    [TestCase]
    public void SaveThenLoad_KeepsEveryCategoryNoteAndSetting()
    {
        var saved = new NoteSet { ShowOnMinimap = true, ShowInWorld = true };
        var keys = saved.AddCategory("Keys", 2);
        var inner = saved.AddCategory("Inner", 3, keys);
        var route = saved.AddCategory("Route", 5);
        var pin = saved.AddPoint(keys, NoteKind.Pin, 100, 200, "Red key");
        saved.AddPoint(inner, NoteKind.Text, 300, 400, "Zoë \"beware\"");
        saved.AddPath(route, [new PathSegment(10, 20, 30, 40), new PathSegment(50, 60, 70, 90)], "Maze");
        saved.SetNoteColour(pin, 4);
        saved.FindCategory(keys)!.ShowLabels = false;
        saved.FindCategory(route)!.Visible = false;

        var loaded = NoteSet.FromBytes(saved.ToBytes())!;

        AssertThat(loaded.Changed).IsFalse();
        AssertThat(loaded.ShowOnMinimap).IsTrue();
        AssertThat(loaded.ShowInWorld).IsTrue();
        AssertThat(loaded.Tree().Select(category => category.Name)).ContainsExactly("Keys", "Inner", "Route");
        var tree = loaded.Tree();
        AssertThat(tree[1].ParentId).IsEqual(tree[0].Id);
        AssertThat(tree[0].ShowLabels).IsFalse();
        AssertThat(tree[2].Visible).IsFalse();
        AssertThat(tree[2].ColourIndex).IsEqual(5);
        AssertThat(tree[0].Notes[0].ColourIndex).IsEqual(4);
        AssertThat(tree[1].Notes[0].Label).IsEqual("Zoë \"beware\"");
        AssertThat(tree[2].Notes[0].Segments)
            .ContainsExactly(
                new PathSegment(10, 20, 30, 40),
                new PathSegment(50, 60, 70, 90));
    }

    [TestCase("")]
    [TestCase("not json {")]
    [TestCase("[1]")]
    [TestCase("""{"version":2,"data":{}}""")]
    public void Load_Garbage_IsNull(string json) =>
        AssertThat(NoteSet.FromBytes(Encoding.UTF8.GetBytes(json))).IsNull();

    [TestCase]
    public void Load_RepairsDanglingParentsAndDuplicateIds()
    {
        const string json = """
            {"version":1,"data":{"showOnMinimap":false,"showInWorld":false,"categories":[
              {"id":1,"parentId":0,"name":"First","colourIndex":1,"visible":true,"showLabels":true,"notes":[]},
              {"id":1,"parentId":0,"name":"Twin","colourIndex":1,"visible":true,"showLabels":true,"notes":[]},
              {"id":5,"parentId":9,"name":"Orphan","colourIndex":1,"visible":true,"showLabels":true,"notes":[]},
              null]}}
            """;

        var loaded = NoteSet.FromBytes(Encoding.UTF8.GetBytes(json))!;

        AssertThat(loaded.Tree().Select(category => category.Name)).ContainsExactly("First", "Orphan");
        AssertThat(loaded.Tree()[1].ParentId).IsEqual(0);
    }

    [TestCase]
    public void AnEmptyFile_StartsWithTheFirstCategory()
    {
        const string json = """{"version":1,"data":{"showOnMinimap":false,"showInWorld":false,"categories":[]}}""";

        var loaded = NoteSet.FromBytes(Encoding.UTF8.GetBytes(json))!;

        AssertThat(loaded.Categories.Select(category => category.Name)).ContainsExactly("My notes");
        AssertThat(loaded.Changed).IsFalse();
    }

    [TestCase]
    public void Empty_StartsWithTheFirstCategory_Unchanged()
    {
        var empty = NoteSet.Empty();

        AssertThat(empty.Categories.Select(category => category.Name)).ContainsExactly("My notes");
        AssertThat(empty.Changed).IsFalse();
    }
}
