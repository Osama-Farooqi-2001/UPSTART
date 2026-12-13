namespace Upstart.Services.Platform
{
    /// <summary>
    /// Resolves a human-useful IP for login alerts: request IP when real,
    /// otherwise the machine's current public Wi‑Fi/network IP.
    /// </summary>
    public interface INetworkIpService
    {
        /// <summary>
        /// Best IP string to embed in a login alert email.
        /// Never throws — falls back to the request IP or "Unknown".
        /// </summary>
        Task<string> ResolveLoginIpAsync(string? requestIp, CancellationToken cancellationToken = default);
    }
}
