namespace Mandeville.Library.Model;

/// <summary>A child who was present at a service (the live version, flngVer = 0).</summary>
public class ChildAttendanceModel
{
    #region Properties

    public Guid flngKey { get; set; }
    public Guid flngServiceKey { get; set; }
    public Guid flngChildKey { get; set; }
    public DateTime fdtmCheckedInAt { get; set; }
    public bool fblnActive { get; set; } = true;
    public string? fstrWho { get; set; }
    public DateTime? fdtmWhen { get; set; }

    #endregion

    #region Read-only (joined)

    public string fstrFirstname { get; set; } = string.Empty;
    public string fstrLastname { get; set; } = string.Empty;
    public Guid? flngParentMemberKey { get; set; }
    public DateTime? fdtmDateOfBirth { get; set; }
    public int? fintAge { get; set; }
    public string? fstrGuardianName { get; set; }
    public string? fstrGuardianPhone { get; set; }
    public string? fstrBranch { get; set; }
    public string? fstrParentName { get; set; }

    #endregion

    #region Calculated

    public string FullName => $"{fstrFirstname} {fstrLastname}";

    /// <summary>True for a member's child, false for a visiting child.</summary>
    public bool IsMembersChild => flngParentMemberKey.HasValue;

    /// <summary>Age in whole years on a date: worked out from the date of birth when there is one.</summary>
    public int? AgeOn(DateTime date) => fdtmDateOfBirth is { } born ? ChildModel.YearsBetween(born, date) : fintAge;

    #endregion
}
