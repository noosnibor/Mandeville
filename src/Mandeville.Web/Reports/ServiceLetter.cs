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
        var first = $"The service recorded a total attendance of {Count(r.TotalAttendance, "person")}.";
        if (r.LetterVisitors == 0) first += " There were no visitors.";
        else
        {
            first += $" There {(r.LetterVisitors == 1 ? "was" : "were")} {Count(r.LetterVisitors, "visitor")}";
            var detail = new List<string>();
            if (r.LetterMale + r.LetterFemale > 0) detail.Add(Pair(r.LetterMale, r.LetterFemale, "male", "female"));
            first += detail.Count > 0 ? $" ({detail[0]})" : "";
            var groups = new List<string>();
            if (r.LetterAdult > 0) groups.Add($"{Count(r.LetterAdult, "adult")} ({Pair(r.LetterAdultMale, r.LetterAdultFemale, "male", "female")})");
            if (r.LetterChild > 0) groups.Add($"{Count(r.LetterChild, "child", "children")} ({Pair(r.LetterChildMale, r.LetterChildFemale, "boy", "girl")})");
            if (groups.Count > 0) first += ": " + JoinAnd(groups);
            first += ".";
            if (r.RegularVisitors > 0 || r.FirstTimeVisitors > 0)
                first += $" {r.RegularVisitors} {(r.RegularVisitors == 1 ? "was a regular visitor" : "were regular visitors")} and {r.FirstTimeVisitors} {(r.FirstTimeVisitors == 1 ? "was a first-time visitor" : "were first-time visitors")}.";
        }

        var also = new List<string>();
        if (r.IncomingPresent > 0) also.Add($"{Count(r.IncomingPresent, "incoming member")} ({Gender(r.IncomingPresentMale, r.IncomingPresentFemale)}) out of {r.IncomingTotal} in the process");
        if (r.MembersPresent > 0) also.Add($"{Count(r.MembersPresent, "member")} from {r.GroupName}");
        if (r.VisitingMembers > 0)
        {
            var branches = r.VisitingByBranch.Select(b => $"{b.Value} from {ShortBranch(b.Key)}").ToList();
            also.Add($"{Count(r.VisitingMembers, "member")} from other campuses" + (branches.Count > 0 ? $" ({JoinAnd(branches)})" : ""));
        }
        if (r.ChildrenPresent > 0)
        {
            var boys = r.MemberChildrenMale + r.VisitingChildrenMale;
            var girls = r.MemberChildrenFemale + r.VisitingChildrenFemale;
            also.Add($"{Count(r.ChildrenPresent, "child", "children")} of members and visiting campuses" + (boys + girls > 0 ? $" ({Pair(boys, girls, "boy", "girl")})" : ""));
        }
        if (also.Count > 0) first += $" Also present {(also.Count == 1 && r.IncomingPresent + r.MembersPresent + r.VisitingMembers + r.ChildrenPresent == 1 ? "was" : "were")} {JoinAnd(also)}.";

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
        static string N(int n) => n.ToString();

        // 1. Visitors: the total, then gender, adults and children, each split male and female
        var visitors = new List<LetterRow> { new("Total visitors", N(r.LetterVisitors), 0, true), new("Males", N(r.LetterMale), 1), new("Females", N(r.LetterFemale), 1) };
        var noGender = r.LetterVisitors - r.LetterMale - r.LetterFemale;
        if (noGender > 0) visitors.Add(new("Gender not recorded", N(noGender), 1));
        visitors.Add(new("Adults", N(r.LetterAdult)));
        visitors.Add(new("Adult males", N(r.LetterAdultMale), 1));
        visitors.Add(new("Adult females", N(r.LetterAdultFemale), 1));
        visitors.Add(new("Children", N(r.LetterChild)));
        visitors.Add(new("Boys", N(r.LetterChildMale), 1));
        visitors.Add(new("Girls", N(r.LetterChildFemale), 1));
        var noAge = r.LetterVisitors - r.LetterAdult - r.LetterChild;
        if (noAge > 0) visitors.Add(new("Age group not recorded", N(noAge)));
        visitors.Add(new("Regular visitors", N(r.RegularVisitors)));
        visitors.Add(new("First-time visitors", N(r.FirstTimeVisitors)));

        // 2. Members and other campuses
        var members = new List<LetterRow>
        {
            new("Incoming members (all in the process)", N(r.IncomingTotal), 0, true),
            new("Present at this service", N(r.IncomingPresent), 1),
            new("Males present", N(r.IncomingPresentMale), 1),
            new("Females present", N(r.IncomingPresentFemale), 1),
            new($"{r.GroupName} members", N(r.MembersPresent)),
            new("Members from other campuses", N(r.VisitingMembers))
        };
        members.AddRange(r.VisitingByBranch.Where(b => b.Value > 0).Select(b => new LetterRow(b.Key, N(b.Value), 1)));
        members.Add(new("Members' children", N(r.MemberChildren)));
        members.Add(new("Boys", N(r.MemberChildrenMale), 1));
        members.Add(new("Girls", N(r.MemberChildrenFemale), 1));
        members.Add(new("Visiting children (other campuses)", N(r.VisitingChildren)));
        members.Add(new("Boys", N(r.VisitingChildrenMale), 1));
        members.Add(new("Girls", N(r.VisitingChildrenFemale), 1));

        // 3. Total attendance adds the groups together
        var total = new List<LetterRow>
        {
            new("Visitors", N(r.LetterVisitors)),
            new("Incoming members present", N(r.IncomingPresent)),
            new($"{r.GroupName} members", N(r.MembersPresent)),
            new("Members from other campuses", N(r.VisitingMembers)),
            new("Members' and visiting children", N(r.ChildrenPresent)),
            new("Total attendance", $"{r.TotalAttendance} persons", 0, true)
        };

        var altar = new List<LetterRow> { new("Total who went to the altar", N(r.WentToAltar), 0, true) };
        altar.AddRange(r.AltarReasons.Select(a => new LetterRow(a.Reason, N(a.Count), 1)));

        var incoming = new List<LetterRow>
        {
            new("In the process", N(r.IncomingTotal)),
            new("Tier 1 completed", N(r.Tier1Done)),
            new("Tier 2 completed", N(r.Tier2Done)),
            new("Interview completed", N(r.InterviewDone)),
            new("Inauguration completed", N(r.InauguratedDone))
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
            new("1. Visitors", visitors),
            new("2. Members and other campuses", members),
            new("3. Total attendance", total),
            new("4. Went to the altar", altar),
            new("5. Incoming members", incoming),
            new("6. Finance", finance, "Collections are recorded by month, so they show the month so far.")
        };

        // Visitors who came and were removed afterwards (numbers only; they are not in the totals above)
        if (r.RemovedVisitors.Count > 0)
        {
            var removed = new List<LetterRow> { new("Removed visitors (not counted above)", N(r.RemovedVisitors.Count), 0, true) };
            removed.AddRange(r.RemovedByReason.Select(x => new LetterRow(x.Reason, N(x.Count), 1)));
            list.Add(new("7. Removed visitors", removed));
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

    /// <summary>"11 males and 28 females" (or boys and girls). A side with none is left out.</summary>
    public static string Pair(int a, int b, string singularA, string singularB)
    {
        var parts = new List<string>();
        if (a > 0) parts.Add($"{a} {(a == 1 ? singularA : PluralOf(singularA))}");
        if (b > 0) parts.Add($"{b} {(b == 1 ? singularB : PluralOf(singularB))}");
        return JoinAnd(parts);
    }

    private static string PluralOf(string word) => word + "s";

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
