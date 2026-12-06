using Mandeville.Library.Model;
using Mandeville.Library.Repository;

namespace Mandeville.Web.Reports;

/// <summary>A visitor who was removed from the lists, with the reason and note that were saved when they were removed.</summary>
public sealed record RemovedVisitor(Guid VisitorKey, string Name, string Reason, string Detail, string? RemovedBy, DateTime RemovedOn);

/// <summary>Finds the visitors who were removed (a removal note exists and the visitor is no longer active) for the reports.</summary>
public static class RemovedVisitorFinder
{
    /// <summary>Everyone removed with a reason, newest first. Visitors deleted before removal notes existed have no reason, so they are not listed.</summary>
    public static async Task<List<RemovedVisitor>> FindAsync(IVisitorRepository visitorRepo, IVisitorNoteRepository noteRepo, CancellationToken ct)
    {
        var gone = (await visitorRepo.SelectVisitor(active: false, cancellationToken: ct)).GroupBy(v => v.flngKey).ToDictionary(g => g.Key, g => g.First());
        if (gone.Count == 0) return [];

        var result = new List<RemovedVisitor>();
        foreach (var g in (await noteRepo.SelectVisitorNote(cancellationToken: ct)).Where(n => gone.ContainsKey(n.flngVisitorKey)).GroupBy(n => n.flngVisitorKey))
        {
            // The latest removal note is the one that counts
            var note = g.Where(n => RemovalNotes.TryGetReason(n.fstrNote, out _)).OrderByDescending(n => n.fdtmNoteDate).ThenByDescending(n => n.fdtmWhen).FirstOrDefault();
            if (note is null) continue;
            RemovalNotes.TryGetReason(note.fstrNote, out var reason);
            var detail = note.fstrNote[(note.fstrNote.IndexOf("): ", StringComparison.Ordinal) is var i and >= 0 ? i + 3 : note.fstrNote.Length)..];
            result.Add(new RemovedVisitor(g.Key, gone[g.Key].FullName, reason, detail, note.fstrWho, note.fdtmNoteDate.Date));
        }
        return result.OrderByDescending(r => r.RemovedOn).ThenBy(r => r.Name).ToList();
    }
}
