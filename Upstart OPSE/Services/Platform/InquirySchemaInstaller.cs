using System.Reflection;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Creates inquiry read-state storage used by the unified Inbox.
    /// </summary>
    public static class InquirySchemaInstaller
    {
        public static async Task EnsureAsync(IServiceProvider services)
        {
            var configuration = services.GetRequiredService<IConfiguration>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("InquirySchemaInstaller");
            var connectionString = configuration.GetConnectionString("Upstart");
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                logger.LogWarning("Inquiry read table was not applied because the database connection is missing.");
                return;
            }

            try
            {
                var sql = ReadEmbeddedScript("33_Platform_Inquiry_Reads.sql");
                if (string.IsNullOrWhiteSpace(sql))
                {
                    logger.LogWarning("Inquiry read script was not found in the API assembly.");
                    return;
                }

                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync();
                foreach (var batch in sql.Split(["\nGO", "\r\nGO"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (string.IsNullOrWhiteSpace(batch) || batch.Equals("GO", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    await using var command = connection.CreateCommand();
                    command.CommandText = batch;
                    command.CommandTimeout = 60;
                    await command.ExecuteNonQueryAsync();
                }

                logger.LogInformation("Inquiry read table is ready.");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Inquiry read table could not be applied at startup.");
            }
        }

        private static string? ReadEmbeddedScript(string suffix)
        {
            var assembly = Assembly.GetExecutingAssembly();
            var name = assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase));
            if (name == null)
            {
                return null;
            }

            using var stream = assembly.GetManifestResourceStream(name);
            if (stream == null)
            {
                return null;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8);
            return reader.ReadToEnd();
        }
    }
}
