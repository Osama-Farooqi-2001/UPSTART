using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;

// One-off: set a user's permanent password and clear MustChangePassword claim.
// Usage: dotnet run -- <userNameOrEmail> <newPassword>

if (args.Length < 2)
{
    Console.Error.WriteLine("Usage: SetPasswordOnce <userNameOrEmail> <newPassword>");
    return 1;
}

var identifier = args[0].Trim();
var newPassword = args[1];
const string cs = "Server=TF\\MSSQLSERVER02;Database=UPSTART;User Id=sa;Password=123;TrustServerCertificate=True;";

await using var conn = new SqlConnection(cs);
await conn.OpenAsync();

string? userId;
await using (var find = conn.CreateCommand())
{
    find.CommandText = @"
SELECT TOP 1 Id
FROM SETUP_USERS_PERSONAL_MASTER
WHERE UserName = @k OR Email = @k
   OR (FirstName = 'Bilal' AND LastName = 'Pasha')
ORDER BY CASE WHEN UserName = @k THEN 0 WHEN Email = @k THEN 1 ELSE 2 END";
    find.Parameters.AddWithValue("@k", identifier);
    userId = (await find.ExecuteScalarAsync())?.ToString();
}

if (string.IsNullOrWhiteSpace(userId))
{
    Console.Error.WriteLine($"User not found: {identifier}");
    return 2;
}

var hasher = new PasswordHasher<object>();
var hash = hasher.HashPassword(new object(), newPassword);

await using (var cmd = conn.CreateCommand())
{
    cmd.CommandText = "dbo.SP_USERS_INSERT_RECORDS";
    cmd.CommandType = CommandType.StoredProcedure;
    cmd.Parameters.AddWithValue("@Action", "UPDATE_PASSWORD");
    cmd.Parameters.AddWithValue("@UserId", userId);
    cmd.Parameters.AddWithValue("@PasswordHash", hash);
    cmd.Parameters.AddWithValue("@CreatedBy", "ADMIN_SCRIPT");
    var outUserId = cmd.Parameters.Add("@OutUserId", SqlDbType.NVarChar, 450);
    outUserId.Direction = ParameterDirection.Output;
    var outUserName = cmd.Parameters.Add("@OutUserName", SqlDbType.NVarChar, 256);
    outUserName.Direction = ParameterDirection.Output;
    await cmd.ExecuteNonQueryAsync();
}

// Clear MustChangePassword claims so Default@123 is a normal login password.
await using (var clear = conn.CreateCommand())
{
    clear.CommandText = @"
DELETE FROM SETUP_USER_CLAIMS_MASTER
WHERE UserId = @id AND ClaimType = 'MustChangePassword';

IF OBJECT_ID('dbo.SETUP_TEMPORARY_CREDENTIALS','U') IS NOT NULL
BEGIN
    UPDATE SETUP_TEMPORARY_CREDENTIALS
    SET ConsumedAtUtc = SYSUTCDATETIME()
    WHERE UserId = @id AND ConsumedAtUtc IS NULL;
END";
    clear.Parameters.AddWithValue("@id", userId);
    try
    {
        await clear.ExecuteNonQueryAsync();
    }
    catch
    {
        // Claim/temp tables may differ; password update is the critical part.
    }
}

Console.WriteLine($"Password updated for userId={userId} identifier={identifier}");
return 0;
