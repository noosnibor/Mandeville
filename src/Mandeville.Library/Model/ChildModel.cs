namespace Mandeville.Library.Model;

/// <summary>
/// A child on record (the live version, flngVer = 0). A member's child has a parent member key.
/// A visiting child has the adult they came with instead.
/// </summary>
public class ChildModel
{
    #region Properties

    public Guid flngKey { get; set; }
    public string fstrFirstname { get; set; } = string.Empty;
    public string fstrLastname { get; set; } = string.Empty;
    public string fstrGender { get; set; } = string.Empty;
    public Guid? flngParentMemberKey { get; set; }
    public DateTime? fdtmDateOfBirth { get; set; }
    /// <summary>Visiting child: the age given at the latest visit.</summary>
    public int? fintAge { get; set; }
    public string? fstrGuardianName { get; set; }
    public string? fstrGuardianPhone { get; set; }
    /// <summary>The WAFIF branch a visiting child came from. Empty means a guest.</summary>
    public string? fstrBranch { get; set; }

    #endregion

    #region Read-only (joined)

    public string? fstrParentName { get; set; }
    public DateTime? fdtmLastVisit { get; set; }

    #endregion

    #region Calculated

    public string FullName => $"{fstrFirstname} {fstrLastname}";

    /// <summary>Age in whole years on a date: worked out from the date of birth when there is one.</summary>
    public int? AgeOn(DateTime date) => fdtmDateOfBirth is { } born ? YearsBetween(born, date) : fintAge;

    /// <summary>Completed years from the date of birth to the date (never below zero).</summary>
    public static int YearsBetween(DateTime born, DateTime date)
    {
        var years = date.Year - born.Year;
        if (born.Date > date.Date.AddYears(-years)) years--;
        return Math.Max(0, years);
    }

    #endregion
}
