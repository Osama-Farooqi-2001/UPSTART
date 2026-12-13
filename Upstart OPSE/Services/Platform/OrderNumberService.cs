using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Upstart.Services.Platform
{
    public interface IOrderNumberService
    {
        /// <summary>Next order number: ORD-2026 + 5-digit sequence (ORD-202600001).</summary>
        Task<string> AllocateAsync(CancellationToken cancellationToken = default);
    }

    public class OrderNumberService : IOrderNumberService
    {
        public const string Prefix = "ORD-2026";

        private readonly AppDbContext _context;

        public OrderNumberService(AppDbContext context) => _context = context;

        public async Task<string> AllocateAsync(CancellationToken cancellationToken = default)
        {
            // Reuse ambient booking/checkout transaction — nested BeginTransaction throws.
            var ownsTransaction = _context.Database.CurrentTransaction == null;
            IDbContextTransaction? tx = null;
            if (ownsTransaction)
                tx = await _context.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await _context.Database.ExecuteSqlRawAsync(
                    """
                    DECLARE @r int;
                    EXEC @r = sp_getapplock
                        @Resource = N'Upstart.OrderNumber',
                        @LockMode = N'Exclusive',
                        @LockOwner = N'Transaction',
                        @LockTimeout = 15000;
                    IF @r < 0 THROW 51001, N'Could not allocate order number lock.', 1;
                    """,
                    cancellationToken);

                var existing = await _context.PlatformOrders
                    .AsNoTracking()
                    .Where(o => o.OrderNumber != null && o.OrderNumber.StartsWith(Prefix))
                    .Select(o => o.OrderNumber)
                    .ToListAsync(cancellationToken);

                var maxSeq = 0;
                foreach (var number in existing)
                {
                    var suffix = number!.Length > Prefix.Length ? number[Prefix.Length..] : string.Empty;
                    if (int.TryParse(suffix, out var n) && n > maxSeq)
                        maxSeq = n;
                }

                var next = $"{Prefix}{(maxSeq + 1):D5}";

                if (ownsTransaction && tx != null)
                    await tx.CommitAsync(cancellationToken);

                return next;
            }
            catch
            {
                if (ownsTransaction && tx != null)
                    await tx.RollbackAsync(cancellationToken);
                throw;
            }
            finally
            {
                if (ownsTransaction && tx != null)
                    await tx.DisposeAsync();
            }
        }
    }
}
