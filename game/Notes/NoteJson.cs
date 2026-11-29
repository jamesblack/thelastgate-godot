using System;
using System.Collections.Generic;
using System.Linq;
using TheLastGate.Saves;

namespace TheLastGate.Notes;

// A set is rebuilt through NoteSet's own methods, so its limits and checks repair whatever a hand edit broke: a
// category whose parent isn't loaded yet goes to the top level, and repeated ids keep the first.
public static class NoteJson
{
    private const int CurrentVersion = 1;

    public static byte[] Save(NoteSet set) =>
        JsonSave.Write(
            CurrentVersion,
            new SetModel(
                set.ShowOnMinimap,
                set.ShowInWorld,
                set.Tree().Select(category => (CategoryModel?)ToModel(category)).ToList()));

    public static NoteSet? Load(ReadOnlySpan<byte> bytes) =>
        JsonSave.Read<SetModel>(bytes, CurrentVersion) is { } model ? FromModel(model) : null;

    private static CategoryModel ToModel(NoteCategory category) => new(
        category.Id,
        category.ParentId,
        category.Name,
        category.ColourIndex,
        category.Visible,
        category.ShowLabels,
        category.Notes
            .Select(note => (NoteModel?)new NoteModel(
                note.Kind,
                note.Label,
                note.TileX,
                note.TileY,
                note.Segments.ToList(),
                note.ColourIndex))
            .ToList());

    private static NoteSet FromModel(SetModel model)
    {
        var set = new NoteSet { ShowOnMinimap = model.ShowOnMinimap, ShowInWorld = model.ShowInWorld };
        var loadedIds = new Dictionary<int, int>();
        foreach (var category in model.Categories ?? [])
        {
            if (category == null || category.Id <= 0 || loadedIds.ContainsKey(category.Id))
            {
                continue;
            }

            var parent = loadedIds.GetValueOrDefault(category.ParentId);
            var id = set.AddCategory(category.Name ?? "", category.ColourIndex, parent);
            if (id == 0 && parent != 0)
            {
                id = set.AddCategory(category.Name ?? "", category.ColourIndex);
            }

            if (id == 0)
            {
                continue;
            }

            loadedIds[category.Id] = id;
            var loaded = set.FindCategory(id)!;
            loaded.Visible = category.Visible;
            loaded.ShowLabels = category.ShowLabels;
            foreach (var note in category.Notes ?? [])
            {
                AddNote(set, id, note);
            }
        }

        set.Changed = false;
        return set;
    }

    private static void AddNote(NoteSet set, int categoryId, NoteModel? note)
    {
        if (note == null)
        {
            return;
        }

        var noteId = note.Kind == NoteKind.Path
            ? set.AddPath(categoryId, note.Segments ?? [], note.Label ?? "")
            : set.AddPoint(categoryId, note.Kind, note.TileX, note.TileY, note.Label ?? "");
        if (noteId != 0 && note.ColourIndex != Note.CategoryColour)
        {
            set.SetNoteColour(noteId, note.ColourIndex);
        }
    }

    private sealed record SetModel(bool ShowOnMinimap, bool ShowInWorld, List<CategoryModel?>? Categories);

    private sealed record CategoryModel(
        int Id,
        int ParentId,
        string? Name,
        int ColourIndex,
        bool Visible,
        bool ShowLabels,
        List<NoteModel?>? Notes);

    private sealed record NoteModel(
        NoteKind Kind,
        string? Label,
        int TileX,
        int TileY,
        List<PathSegment>? Segments,
        int ColourIndex);
}
