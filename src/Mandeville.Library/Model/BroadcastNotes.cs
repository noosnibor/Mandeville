using System.Security.Cryptography;
using System.Text;

namespace Mandeville.Library.Model;

/// <summary>
/// The visitor note saved for each broadcast message. A broadcast is known by a short code worked out from its wording,
/// so sending the same message again skips the people who already got it, and a stopped broadcast can be carried on later.
/// </summary>
public static class BroadcastNotes
{
    /// <summary>A short code for the message wording (the same wording always gives the same code).</summary>
    public static string Id(string template)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes((template ?? string.Empty).Trim()));
        return Convert.ToHexString(hash, 0, 4);
    }

    /// <summary>The note saved when a broadcast reached a visitor.</summary>
    public static string SentText(string id, string channel, string message) => $"Broadcast {id} sent by {channel}: {Preview(message)}";

    /// <summary>The note saved when a broadcast could not be sent, so the visitor is followed up another way.</summary>
    public static string FailedText(string id, string channel) => $"Broadcast {id} NOT sent by {channel}. Follow up another way.";

    public static bool IsSent(string? note, string id) => note is not null && note.StartsWith($"Broadcast {id} sent by", StringComparison.Ordinal);

    public static bool IsFailed(string? note, string id) => note is not null && note.StartsWith($"Broadcast {id} NOT sent", StringComparison.Ordinal);

    /// <summary>The newest note (sent or failed) for the broadcast; a later note replaces an earlier one.</summary>
    public static VisitorNoteModel? Latest(IEnumerable<VisitorNoteModel> notes, string id) =>
        notes.Where(n => IsSent(n.fstrNote, id) || IsFailed(n.fstrNote, id))
             .OrderByDescending(n => n.fdtmNoteDate).ThenByDescending(n => n.fdtmWhen).FirstOrDefault();

    private static string Preview(string message)
    {
        var one = string.Join(' ', (message ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return one.Length <= 120 ? one : one[..119] + "…";
    }
}
