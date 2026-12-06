namespace Mandeville.Library.Model;

/// <summary>
/// The visitor note saved when a visitor is removed from the lists. The note keeps the reason and what the person wrote,
/// and the reports read it back to count removed visitors by reason.
/// </summary>
public static class RemovalNotes
{
    private const string Prefix = "Removed (";

    /// <summary>The note text, for example "Removed (Cannot reach): Number is disconnected."</summary>
    public static string Text(string reason, string? note)
    {
        var detail = string.Join(' ', (note ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var text = $"{Prefix}{reason}): {detail}";
        return text.Length <= 500 ? text : text[..499] + "…";
    }

    /// <summary>True when the note is a removal note, with the reason that was chosen.</summary>
    public static bool TryGetReason(string? note, out string reason)
    {
        reason = string.Empty;
        if (note is null || !note.StartsWith(Prefix, StringComparison.Ordinal)) return false;
        var end = note.IndexOf(')', Prefix.Length);
        if (end < 0) return false;
        reason = note[Prefix.Length..end];
        return reason.Length > 0;
    }

    /// <summary>Counts for every known reason (even with 0), then any other reason found, so the total always adds up.</summary>
    public static List<(string Reason, int Count)> Summarise(IEnumerable<string> reasons)
    {
        var list = reasons.ToList();
        var result = FixedLists.RemovalReasons.Select(r => (r, list.Count(x => string.Equals(x, r, StringComparison.OrdinalIgnoreCase)))).ToList();
        foreach (var other in list.Where(x => !FixedLists.RemovalReasons.Contains(x, StringComparer.OrdinalIgnoreCase)).GroupBy(x => x, StringComparer.OrdinalIgnoreCase))
            result.Add((other.Key, other.Count()));
        return result;
    }
}
