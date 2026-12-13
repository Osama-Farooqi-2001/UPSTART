using Microsoft.Extensions.Caching.Memory;

namespace Upstart.Services.Platform.Yuta
{
    public interface IYutaRateLimiter
    {
        bool TryAcquire(string userId);
    }

    public class YutaRateLimiter : IYutaRateLimiter
    {
        private readonly IMemoryCache _cache;
        private const int LimitPerMinute = 20;

        public YutaRateLimiter(IMemoryCache cache) => _cache = cache;

        public bool TryAcquire(string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            var key = $"yuta:rl:{userId}:{DateTime.UtcNow:yyyyMMddHHmm}";
            var count = _cache.GetOrCreate(key, e =>
            {
                e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2);
                return 0;
            });

            if (count >= LimitPerMinute)
            {
                return false;
            }

            _cache.Set(key, count + 1, TimeSpan.FromMinutes(2));
            return true;
        }
    }
}
