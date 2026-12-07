using Mandeville.Library.Model;

namespace Mandeville.Web.Reports;

/// <summary>One line of a letter table. Level 1 is an indented detail line (for example "Males" under "First-time visitors").</summary>
public sealed record LetterRow(string Label, string Value, int Level = 0, bool Strong = false);

/// <summary>A numbered part of the letter.</summary>
public sealed record LetterSection(string Title, List<LetterRow> Rows, string? Note = null);

/// <summary>
/// Turns a <see cref="ServiceReport"/> into the letter that is shown on screen, printed as the PDF and sent by email,
/// so all three always say the same thing. Numbers are written as digits (4, not four).
/// </summary>
public static class ServiceLetter
{
    #region Wording that can be edited

    public static string DefaultAddressedTo(IConfiguration configuration) =>
        configuration["Reports:AddressedTo"] ?? "Campus Pastors Christopher Samuels and Nickiann Samuels";

    public static string Title(ServiceReport r) => $"Attendance Report – {r.ServiceName}";

    public static string DateText(ServiceReport r) => r.ServiceDate.ToString("MMMM d, yyyy");

    /// <summary>The greeting paragraph (what the person can change).</summary>
    public static string Greeting(ServiceReport r) =>
        !string.IsNullOrWhiteSpace(r.GreetingText) ? r.GreetingText.Trim() : SuggestedGreeting(r);

    /// <summary>The summary text (what the person can change).</summary>
    public static string Summary(ServiceReport r) =>
        !string.IsNullOrWhiteSpace(r.SummaryText) ? r.SummaryText.Trim() : SuggestedSummary(r);

    public static string SuggestedGreeting(ServiceReport r)
    {
        var who = r.AddressedTo.StartsWith("Campus Pastor", StringComparison.OrdinalIgnoreCase) ? "Campus Pastors" : "Pastors";
        return $"Greetings {who},\n\nPlease see below the attendance report for the {r.GroupName} {r.ServiceName} service held on {DateText(r)}.";
    }

    public static string SuggestedSummary(ServiceReport r)
    {
        var parts = new List<string>();
        if (r.RegularVisitors > 0) parts.Add(Count(r.RegularVisitors, "regular visitor"));
        if (r.IncomingPresent > 0) parts.Add($"{Count(r.IncomingPresent, "incoming member")} ({Gender(r.IncomingPresentMale, r.IncomingPresentFemale)})");
        if (r.FirstTimeVisitors > 0) parts.Add($"{Count(r.FirstTimeVisitors, "first-time visitor")} ({Gender(r.FirstTimeMale, r.FirstTimeFemale)})");
        if (r.VisitingMembers > 0)
        {
            var branches = r.VisitingByBranch.Select(b => $"{b.Value} from {ShortBranch(b.Key)}").ToList();
            parts.Add($"{Count(r.VisitingMembers, "member")} from other campuses" + (branches.Count > 0 ? $" ({JoinAnd(branches)})" : ""));
        }
        if (r.MembersPresent > 0) parts.Add($"{Count(r.MembersPresent, "member")} from {r.GroupName}");
        if (r.ChildrenPresent > 0) parts.Add(Count(r.ChildrenPresent, "child", "children"));

        var first = $"The service recorded a total attendance of {Count(r.TotalAttendance, "person")}." + (parts.Count > 0 ? $" This comprised {JoinAnd(parts)}." : "");

        var second = new List<string>();
        if (r.WentToAltar == 0) second.Add("No one went to the altar.");
        else
        {
            var reasons = r.AltarReasons.Where(x => x.Count > 0).Select(x => $"{x.Count} for {x.Reason.ToLowerInvariant()}").ToList();
            second.Add($"{Count(r.WentToAltar, "person")} went to the altar" + (reasons.Count > 0 ? $": {JoinAnd(reasons)}." : "."));
        }
        if (r.IncomingTotal > 0)
        {
            var done = r.Tier1Done + r.Tier2Done + r.InterviewDone + r.InauguratedDone;
            second.Add(done == 0
                ? $"{Count(r.IncomingTotal, "incoming member")} {(r.IncomingTotal == 1 ? "is" : "are")} in the process, and none have yet completed Tier 1, Tier 2, the interview or the inauguration."
                : $"{Count(r.IncomingTotal, "incoming member")} {(r.IncomingTotal == 1 ? "is" : "are")} in the process: {r.Tier1Done} completed Tier 1, {r.Tier2Done} completed Tier 2, {r.InterviewDone} completed the interview and {r.InauguratedDone} completed the inauguration.");
        }
        second.Add(r.TotalCollected == 0
            ? $"No collections have been recorded for {r.FinanceMonth} so far."
            : $"${r.TotalCollected:N2} has been collected for {r.FinanceMonth} so far.");

        return string.Join("\n\n", first, string.Join(" ", second), "We give God thanks for the continued participation, fellowship and growth of the ministry.");
    }

    #endregion

    #region Tables

    public static List<LetterSection> Sections(ServiceReport r)
    {
        var attendance = new List<LetterRow>
        {
            new("Regular visitors", r.RegularVisitors.ToString()),
            new("Incoming members", r.IncomingPresent.ToString()),
            new("Males", r.IncomingPresentMale.ToString(), 1),
            new("Females", r.IncomingPresentFemale.ToString(), 1),
            new("First-time visitors", r.FirstTimeVisitors.ToString()),
            new("Males", r.FirstTimeMale.ToString(), 1),
            new("Females", r.FirstTimeFemale.ToString(), 1)
        };
        if (r.ChildrenPresent > 0) attendance.Add(new("Children (members' and visiting)", r.ChildrenPresent.ToString()));
        attendance.Add(new("Members from other campuses", r.VisitingMembers.ToString()));
        attendance.AddRange(r.VisitingByBranch.Where(b => b.Value > 0).Select(b => new LetterRow(b.Key, b.Value.ToString(), 1)));
        attendance.Add(new($"{r.GroupName} members", r.MembersPresent.ToString()));
        attendance.Add(new("Total attendance", $"{r.TotalAttendance} persons", 0, true));

        var altar = new List<LetterRow> { new("Total who went to the altar", r.WentToAltar.ToString(), 0, true) };
        altar.AddRange(r.AltarReasons.Select(a => new LetterRow(a.Reason, a.Count.ToString(), 1)));

        var incoming = new List<LetterRow>
        {
            new("In the process", r.IncomingTotal.ToString()),
            new("Tier 1 completed", r.Tier1Done.ToString()),
            new("Tier 2 completed", r.Tier2Done.ToString()),
            new("Interview completed", r.InterviewDone.ToString()),
            new("Inauguration completed", r.InauguratedDone.ToString())
        };

        var finance = new List<LetterRow>
        {
            new("Dues collected", Money(r.DuesCollected)),
            new("Other collections", Money(r.OtherCollected)),
            new("Total collected", Money(r.TotalCollected), 0, true),
            new($"Expenses ({r.ExpensesFrom:d MMM} to {r.ServiceDate:d MMM})", Money(r.Expenses))
        };

        var list = new List<LetterSection>
        {
            new("1. Attendance", attendance),
            new("2. Went to the altar", altar),
            new("3. Incoming members", incoming),
            new("4. Finance", finance, "Collections are recorded by month, so they show the month so far.")
        };

        // Visitors who came and were removed afterwards (numbers only; they are not in the totals above)
        if (r.RemovedVisitors.Count > 0)
        {
            var removed = new List<LetterRow> { new("Removed visitors (not counted above)", r.RemovedVisitors.Count.ToString(), 0, true) };
            removed.AddRange(r.RemovedByReason.Select(x => new LetterRow(x.Reason, x.Count.ToString(), 1)));
            list.Add(new("5. Removed visitors", removed));
        }
        return list;
    }

    #endregion

    #region Helpers

    public static string Money(decimal value) => "$" + value.ToString("N2");

    /// <summary>"1 regular visitor", "21 regular visitors".</summary>
    public static string Count(int n, string singular, string? plural = null) => $"{n} {(n == 1 ? singular : plural ?? singular + "s")}";

    /// <summary>"all female", "1 male and 3 females".</summary>
    public static string Gender(int male, int female)
    {
        if (male == 0 && female == 0) return "gender not recorded";
        if (male == 0) return "all female";
        if (female == 0) return "all male";
        return $"{male} {(male == 1 ? "male" : "males")} and {female} {(female == 1 ? "female" : "females")}";
    }

    /// <summary>"A, B and C".</summary>
    public static string JoinAnd(IReadOnlyList<string> items) => items.Count switch
    {
        0 => string.Empty,
        1 => items[0],
        _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1]
    };

    private static string ShortBranch(string branch) => branch.StartsWith("WAFIF ", StringComparison.OrdinalIgnoreCase) ? branch[6..] : branch;

    #endregion
}
