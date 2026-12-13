using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Upstart.Helpers;

namespace Upstart.Services.Platform
{
    /// <summary>
    /// When the HTTP peer is loopback (local Vite → API), looks up the current
    /// public IP of this machine's active Wi‑Fi/network so login emails show a
    /// real address instead of 127.0.0.1 / ::1.
    /// </summary>
    public sealed class NetworkIpService : INetworkIpService
    {
        private static readonly string[] PublicIpEndpoints =
        {
            "https://api.ipify.org",
            "https://checkip.amazonaws.com",
            "https://icanhazip.com",
        };

        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<NetworkIpService> _logger;
        private readonly SemaphoreSlim _gate = new(1, 1);

        private string? _cachedPublicIp;
        private DateTime _cacheExpiresUtc = DateTime.MinValue;

        public NetworkIpService(IHttpClientFactory httpClientFactory, ILogger<NetworkIpService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task<string> ResolveLoginIpAsync(string? requestIp, CancellationToken cancellationToken = default)
        {
            var trimmed = string.IsNullOrWhiteSpace(requestIp) ? null : requestIp.Trim();
            var wifiLan = TryGetActiveWifiLanIp();

            // Real remote client (production / remote browser) — keep it.
            if (!ClientIpResolver.IsUnusableForAudit(trimmed))
            {
                return wifiLan is null ? trimmed! : $"{trimmed} (Wi‑Fi LAN {wifiLan})";
            }

            var publicIp = await GetPublicIpCachedAsync(cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(publicIp) && !string.IsNullOrWhiteSpace(wifiLan))
            {
                return $"{publicIp} (Wi‑Fi LAN {wifiLan})";
            }

            if (!string.IsNullOrWhiteSpace(publicIp))
            {
                return publicIp;
            }

            if (!string.IsNullOrWhiteSpace(wifiLan))
            {
                return $"Wi‑Fi LAN {wifiLan}";
            }

            return string.IsNullOrWhiteSpace(trimmed) ? ClientIpResolver.Unknown : trimmed;
        }

        private async Task<string?> GetPublicIpCachedAsync(CancellationToken cancellationToken)
        {
            if (!string.IsNullOrWhiteSpace(_cachedPublicIp) && DateTime.UtcNow < _cacheExpiresUtc)
            {
                return _cachedPublicIp;
            }

            await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (!string.IsNullOrWhiteSpace(_cachedPublicIp) && DateTime.UtcNow < _cacheExpiresUtc)
                {
                    return _cachedPublicIp;
                }

                var fetched = await FetchPublicIpAsync(cancellationToken).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(fetched))
                {
                    _cachedPublicIp = fetched;
                    _cacheExpiresUtc = DateTime.UtcNow.AddMinutes(10);
                    _logger.LogInformation("Resolved current public network IP for login alerts: {PublicIp}", fetched);
                }

                return fetched;
            }
            finally
            {
                _gate.Release();
            }
        }

        private async Task<string?> FetchPublicIpAsync(CancellationToken cancellationToken)
        {
            var client = _httpClientFactory.CreateClient("PublicIpLookup");

            foreach (var endpoint in PublicIpEndpoints)
            {
                try
                {
                    using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    cts.CancelAfter(TimeSpan.FromSeconds(4));

                    var raw = (await client.GetStringAsync(endpoint, cts.Token).ConfigureAwait(false)).Trim();
                    if (IPAddress.TryParse(raw, out var parsed) && !IPAddress.IsLoopback(parsed))
                    {
                        if (parsed.IsIPv4MappedToIPv6)
                        {
                            parsed = parsed.MapToIPv4();
                        }

                        return parsed.ToString();
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException || cancellationToken.IsCancellationRequested)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }

                    _logger.LogDebug(ex, "Public IP lookup failed via {Endpoint}.", endpoint);
                }
            }

            _logger.LogWarning("Could not resolve public Wi‑Fi/network IP from external lookup services.");
            return null;
        }

        /// <summary>IPv4 of the active Wi‑Fi adapter, else Ethernet LAN.</summary>
        internal static string? TryGetActiveWifiLanIp()
        {
            try
            {
                string? ethernetFallback = null;

                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up)
                    {
                        continue;
                    }

                    if (nic.NetworkInterfaceType is not (NetworkInterfaceType.Wireless80211 or NetworkInterfaceType.Ethernet))
                    {
                        continue;
                    }

                    var ipv4 = nic.GetIPProperties().UnicastAddresses
                        .Select(a => a.Address)
                        .FirstOrDefault(a =>
                            a.AddressFamily == AddressFamily.InterNetwork
                            && !IPAddress.IsLoopback(a)
                            && !IsLinkLocal(a));

                    if (ipv4 is null)
                    {
                        continue;
                    }

                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Wireless80211)
                    {
                        return ipv4.ToString();
                    }

                    ethernetFallback ??= ipv4.ToString();
                }

                return ethernetFallback;
            }
            catch
            {
                // Non-fatal — email still sends without LAN detail.
            }

            return null;
        }

        private static bool IsLinkLocal(IPAddress address)
        {
            // 169.254.0.0/16
            var bytes = address.GetAddressBytes();
            return bytes.Length == 4 && bytes[0] == 169 && bytes[1] == 254;
        }
    }
}
