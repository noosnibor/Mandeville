using Dapper;
using Mandeville.Data;
using Mandeville.Library.Model;
using System.Data;
using static Mandeville.Library.Repository.RepositoryHelper;

namespace Mandeville.Library.Repository;

#region Contract

/// <summary>Data access for the visitors who asked not to get broadcast messages (versioned: flngVer = 0 is the live row).</summary>
public interface IVisitorDoNotContactRepository
{
    /// <summary>The keys of the visitors marked "Don't send again".</summary>
    Task<List<Guid>> SelectDoNotContact(CancellationToken cancellationToken = default);

    /// <summary>Marks a visitor "Don't send again" (true), or allows broadcast messages again (false).</summary>
    Task<ToastMessageModel> SetDoNotContact(Guid visitorKey, bool doNotContact, string? who, CancellationToken cancellationToken = default);
}

#endregion

public class VisitorDoNotContactRepository(IDataAccess dataAccess) : IVisitorDoNotContactRepository
{
    #region Private Fields

    private readonly IDataAccess __dataAccess = dataAccess;

    #endregion

    #region Query Operations

    /// <inheritdoc />
    public async Task<List<Guid>> SelectDoNotContact(CancellationToken cancellationToken = default)
    {
        var result = await WithCancellation(
            __dataAccess.QueryAsync<Guid>("mandeville.sp_SelectVisitorDoNotContact", CommandType.StoredProcedure, new DynamicParameters()),
            cancellationToken);

        return AsSafeList(result);
    }

    #endregion

    #region Command Operations

    /// <inheritdoc />
    public async Task<ToastMessageModel> SetDoNotContact(Guid visitorKey, bool doNotContact, string? who, CancellationToken cancellationToken = default)
    {
        try
        {
            var parameters = new DynamicParameters();
            parameters.Add("@flngKey", visitorKey);
            parameters.Add("@fblnDoNotContact", doNotContact);
            parameters.Add("@fstrWho", who);
            parameters.Add("@fdtmWhen", AppClock.Now);

            var rows = await WithCancellation(
                __dataAccess.ExecuteAsync("mandeville.sp_SetVisitorDoNotContact", CommandType.StoredProcedure, parameters),
                cancellationToken);

            return rows >= 1 ? Success(doNotContact ? "This visitor will be left out of broadcast messages." : "This visitor can get broadcast messages again.") : FromRowCount(0, false, "Visitor");
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { return FromException(ex); }
    }

    #endregion
}
