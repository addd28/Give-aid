using System.Data;
using GiveAid.Api.Data;
using GiveAid.Api.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GiveAid.Api.Infrastructure;

public static class FinancialLock
{
    public static async Task Acquire(GiveAidDbContext db, string resource, CancellationToken ct, bool shared = false)
    {
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("Financial lock requires a transaction.");
        var code = new SqlParameter("@result", SqlDbType.Int) { Direction = ParameterDirection.Output };
        await db.Database.ExecuteSqlRawAsync("""
            EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode=@mode,
                @LockOwner='Transaction', @LockTimeout=5000;
            """, [code, new SqlParameter("@resource", SqlDbType.NVarChar, 255) { Value = resource },
                new SqlParameter("@mode", SqlDbType.VarChar, 32) { Value = shared ? "Shared" : "Exclusive" }], ct);
        if ((int)code.Value < 0) throw new ApiProblemException(409, "Your request is being processed. Check your history before trying again.");
    }
}
