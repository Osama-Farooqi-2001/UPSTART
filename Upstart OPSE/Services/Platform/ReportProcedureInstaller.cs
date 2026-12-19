using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Applies the report stored procedures on startup so a newly published API
    /// can run reports even when the SQL scripts were not executed by hand.
    /// </summary>
    public static class ReportProcedureInstaller
    {
        private static readonly string[] ScriptSuffixes =
        {
            "31_Report_Stored_Procedures.sql",
            "32_Courier_Marketing_Report_Procedures.sql"
        };

        public static async Task EnsureAsync(IServiceProvider services)
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("ReportProcedureInstaller");
            var connectionString = configuration.GetConnectionString("Upstart");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                logger.LogWarning("Report procedures were not applied because the database connection is missing.");
                return;
            }

            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();

                foreach (var suffix in ScriptSuffixes)
                {
                    var sql = ReadEmbeddedScript(suffix);
                    if (sql == null)
                    {
                        logger.LogWarning("Report script {Script} was not found in the API assembly.", suffix);
                        continue;
                    }

                    foreach (var batch in SplitBatches(sql))
                    {
                        await using var command = connection.CreateCommand();
                        command.CommandText = batch;
                        command.CommandTimeout = 120;
                        await command.ExecuteNonQueryAsync();
                    }

                    logger.LogInformation("Applied report script {Script}.", suffix);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Report stored procedures could not be applied at startup.");
            }
        }

        private static string? ReadEmbeddedScript(string suffix)
        {
            var assembly = typeof(ReportProcedureInstaller).Assembly;
            var name = assembly.GetManifestResourceNames()
                .FirstOrDefault(resource => resource.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            if (name == null) return null;

            using var stream = assembly.GetManifestResourceStream(name);
            if (stream == null) return null;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        private static IEnumerable<string> SplitBatches(string sql)
        {
            var batches = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
            foreach (var batch in batches)
            {
                var text = batch.Trim();
                if (text.Length == 0) continue;
                if (text.StartsWith("USE ", StringComparison.OrdinalIgnoreCase)) continue;
                yield return text;
            }
        }
    }
}
