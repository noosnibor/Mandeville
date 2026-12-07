using System.Collections.Concurrent;

namespace Mandeville.Web.Reports;

/// <summary>The wording a person changed for one service's letter (who it is addressed to, the greeting and the summary).</summary>
public sealed record LetterText(string? To, string? Greeting, string? Summary);

/// <summary>
/// Keeps the edited wording of each service letter while the app is running, so the screen, the PDF download and the email all use the same text.
/// A null value means "use the suggested wording".
/// </summary>
public class ReportTextStore
{
    private readonly ConcurrentDictionary<Guid, LetterText> __texts = new();

    public LetterText? Get(Guid serviceKey) => __texts.TryGetValue(serviceKey, out var t) ? t : null;

    public void Set(Guid serviceKey, LetterText text)
    {
        if (text.To is null && text.Greeting is null && text.Summary is null) __texts.TryRemove(serviceKey, out _);
        else __texts[serviceKey] = text;
    }

    public void Clear(Guid serviceKey) => __texts.TryRemove(serviceKey, out _);
}
