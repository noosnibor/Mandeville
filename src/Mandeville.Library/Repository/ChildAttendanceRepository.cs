using Dapper;
using Mandeville.Data;
using Mandeville.Library.Model;
using System.Data;
using static Mandeville.Library.Repository.RepositoryHelper;

namespace Mandeville.Library.Repository;

#region Contract

/// <summary>Data access for children and their attendance (versioned: flngVer = 0 is the live row).</summary>
public interface IChildAttendanceRepository
{
    /// <summary>Children on record: members' children (true) or visiting children (false).</summary>
    Task<List<ChildModel>> SelectChild(bool membersChildren, CancellationToken cancellationToken = default);

    /// <summary>Children present at a service (or at every service when no key is given).</summary>
    Task<List<ChildAttendanceModel>> SelectChildAttendance(Guid? serviceKey = null, bool? active = true, CancellationToken cancellationToken = default);

    /// <summary>Saves the child's details (finding a returning child, or creating a new one) and marks them present.</summary>
    Task<ToastMessageModel> AddChildAttendance(Guid serviceKey, ChildModel child, string? who, CancellationToken cancellationToken = default);

    /// <summary>Marks a child already on record present. The child's details are not changed.</summary>
    Task<ToastMessageModel> MarkChildPresent(Guid serviceKey, ChildModel child, string? who, CancellationToken cancellationToken = default);

    /// <summary>Removes a child from a service (soft delete). The child stays on record.</summary>
    Task<ToastMessageModel> DeleteChildAttendance(Guid key, string? who, CancellationToken cancellationToken = default);
}

#endregion

public class ChildAttendanceRepository(IDataAccess dataAccess) : IChildAttendanceRepository
{
    #region Private Fields

    private readonly IDataAccess __dataAccess = dataAccess;

    #endregion

    #region Query Operations

    /// <inheritdoc />
    public async Task<List<ChildModel>> SelectChild(bool membersChildren, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@fblnMemberChild", membersChildren);

        var result = await WithCancellation(
            __dataAccess.QueryAsync<ChildModel>("mandeville.sp_SelectChild", CommandType.StoredProcedure, parameters),
            cancellationToken);

        return AsSafeList(result);
    }

    /// <inheritdoc />
    public async Task<List<ChildAttendanceModel>> SelectChildAttendance(Guid? serviceKey = null, bool? active = true, CancellationToken cancellationToken = default)
    {
        var parameters = new DynamicParameters();
        parameters.Add("@flngServiceKey", serviceKey);
        parameters.Add("@fblnActive", active);

        var result = await WithCancellation(
            __dataAccess.QueryAsync<ChildAttendanceModel>("mandeville.sp_SelectChildAttendance", CommandType.StoredProcedure, parameters),
            cancellationToken);

        return AsSafeList(result);
    }

    #endregion

    #region Command Operations

    /// <inheritdoc />
    public async Task<ToastMessageModel> AddChildAttendance(Guid serviceKey, ChildModel child, string? who, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(child.fstrFirstname) || string.IsNullOrWhiteSpace(child.fstrLastname) || string.IsNullOrWhiteSpace(child.fstrGender))
            return Invalid("Please enter the child's first name, last name and gender");

        if (child.flngParentMemberKey is null &&
            (child.fintAge is null || string.IsNullOrWhiteSpace(child.fstrGuardianName) || string.IsNullOrWhiteSpace(child.fstrGuardianPhone)))
            return Invalid("Please enter the age, and the name and phone number of the adult the child came with");

        return await SaveAsync(serviceKey, child, withDetails: true, who, cancellationToken);
    }

    /// <inheritdoc />
    public Task<ToastMessageModel> MarkChildPresent(Guid serviceKey, ChildModel child, string? who, CancellationToken cancellationToken = default) =>
        SaveAsync(serviceKey, child, withDetails: false, who, cancellationToken);

    /// <inheritdoc />
    public async Task<ToastMessageModel> DeleteChildAttendance(Guid key, string? who, CancellationToken cancellationToken = default)
    {
        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("@flngKey", key);
            parameters.Add("@fstrWho", who);
            parameters.Add("@fdtmWhen", AppClock.Now);

            var rows = await WithCancellation(
                __dataAccess.ExecuteAsync("mandeville.sp_DeleteChildAttendance", CommandType.StoredProcedure, parameters),
                cancellationToken);

            return FromDelete(rows, "Child attendance");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { return FromException(ex); }
    }

    #endregion

    #region Helpers

    /// <summary>One stored procedure does both jobs. Without a first name it only marks the child (by key) present.</summary>
    private async Task<ToastMessageModel> SaveAsync(Guid serviceKey, ChildModel child, bool withDetails, string? who, CancellationToken cancellationToken)
    {
        try
        {
            var now = AppClock.Now;
            var parameters = new DynamicParameters();
            parameters.Add("@flngKey", Guid.NewGuid());
            parameters.Add("@flngServiceKey", serviceKey);
            parameters.Add("@flngChildKey", child.flngKey == Guid.Empty ? null : (Guid?)child.flngKey);
            parameters.Add("@fstrFirstname", withDetails ? child.fstrFirstname.Trim() : null);
            parameters.Add("@fstrLastname", withDetails ? child.fstrLastname.Trim() : null);
            parameters.Add("@fstrGender", withDetails ? child.fstrGender : null);
            parameters.Add("@flngParentMemberKey", child.flngParentMemberKey);
            parameters.Add("@fdtmDateOfBirth", child.fdtmDateOfBirth, DbType.DateTime);
            parameters.Add("@fintAge", child.fintAge, DbType.Int32);
            parameters.Add("@fstrGuardianName", child.fstrGuardianName?.Trim(), DbType.String);
            parameters.Add("@fstrGuardianPhone", child.fstrGuardianPhone?.Trim(), DbType.String);
            parameters.Add("@fstrBranch", string.IsNullOrWhiteSpace(child.fstrBranch) ? null : child.fstrBranch.Trim(), DbType.String);
            parameters.Add("@fdtmCheckedInAt", now);
            parameters.Add("@fstrWho", who);
            parameters.Add("@fdtmWhen", now);

            var rows = await WithCancellation(
                __dataAccess.ExecuteAsync("mandeville.sp_AddChildAttendance", CommandType.StoredProcedure, parameters),
                cancellationToken);

            return rows >= 1 ? Success($"{child.FullName.Trim()} is marked present.") : FromRowCount(0, true, "Child");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { return FromException(ex); }
    }

    #endregion
}
