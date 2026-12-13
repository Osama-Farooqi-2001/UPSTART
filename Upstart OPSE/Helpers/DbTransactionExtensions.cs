using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Upstart.Helpers
{
    public static class DbTransactionExtensions
    {
        /// <summary>
        /// Starts a database transaction when the provider supports it and none is active.
        /// Returns null otherwise (for example the in-memory provider used in unit tests, or when the
        /// caller already owns a transaction), so callers can use <c>await using</c> unconditionally.
        /// </summary>
        public static async Task<IDbContextTransaction?> BeginTransactionIfSupportedAsync(
            this DbContext context,
            CancellationToken cancellationToken = default)
        {
            if (!context.Database.IsRelational() || context.Database.CurrentTransaction != null)
            {
                return null;
            }

            return await context.Database.BeginTransactionAsync(cancellationToken);
        }
    }
}
