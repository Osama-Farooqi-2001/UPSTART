using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// Adds the profile banner column. Profile queries select it, so it must exist before requests are served.
    /// </summary>
    public static class ProfileBannerSchemaInstaller
    {
        private const string ScriptName = "34_Add_BannerImageUrl.sql";

        public static async Task EnsureAsync(IServiceProvider services)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("ProfileBannerSchemaInstaller");

            try
            {
                await using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ScriptName)
                    ?? throw new InvalidOperationException($"{ScriptName} is not embedded in the API assembly.");
                using var reader = new StreamReader(stream);
                var sql = await reader.ReadToEndAsync();

                await using var scope = services.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await context.Database.ExecuteSqlRawAsync(sql);

                logger.LogInformation("Profile banner column is ready.");
            }
            catch (Exception ex)
            {
                logger.LogCritical(
                    ex,
                    "Profile banner column could not be added. Profile requests will fail until Scripts/{Script} is run.",
                    ScriptName);
            }
        }
    }
}
