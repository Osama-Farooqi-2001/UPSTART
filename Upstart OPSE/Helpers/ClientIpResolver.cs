using System.Net;
using Microsoft.AspNetCore.Http;

namespace Upstart.Helpers
{
    /// <summary>
    /// Resolves the end-user IP for login alerts and audit fields.
    /// Prefers proxy headers (X-Forwarded-For / X-Real-IP) then the connection remote address.
    /// </summary>
    public static class ClientIpResolver
    {
        public const string Unknown = "Unknown";

        /// <summary>Best-effort public/client IP for the current HTTP request.</summary>
        public static string GetClientIp(HttpContext? httpContext)
        {
            if (httpContext == null)
            {
                return Unknown;
            }

            // 1) Standard reverse-proxy chain (left-most is original client).
            var forwarded = FirstIpFromHeader(httpContext.Request.Headers["X-Forwarded-For"].ToString());
            if (forwarded != null)
            {
                return forwarded;
            }

            // 2) Common single-IP proxy header.
            var realIp = FirstIpFromHeader(httpContext.Request.Headers["X-Real-IP"].ToString());
            if (realIp != null)
            {
                return realIp;
            }

            // 3) Cloudflare (if ever placed in front).
            var cf = FirstIpFromHeader(httpContext.Request.Headers["CF-Connecting-IP"].ToString());
            if (cf != null)
            {
                return cf;
            }

            // 4) Direct socket peer (after UseForwardedHeaders this is already rewritten).
            var remote = httpContext.Connection.RemoteIpAddress;
            if (remote != null)
            {
                return NormalizeIp(remote);
            }

            return Unknown;
        }

        /// <summary>
        /// True when the value is missing, unknown, or loopback — not useful alone in login emails
        /// (common when the Vite dev proxy hits the API as 127.0.0.1 / ::1).
        /// </summary>
        public static bool IsUnusableForAudit(string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip) || string.Equals(ip.Trim(), Unknown, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!IPAddress.TryParse(ip.Trim(), out var parsed))
            {
                return true;
            }

            if (parsed.IsIPv4MappedToIPv6)
            {
                parsed = parsed.MapToIPv4();
            }

            return IPAddress.IsLoopback(parsed);
        }

        private static string? FirstIpFromHeader(string? headerValue)
        {
            if (string.IsNullOrWhiteSpace(headerValue))
            {
                return null;
            }

            // X-Forwarded-For: client, proxy1, proxy2
            foreach (var part in headerValue.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var candidate = part;

                // Strip optional port: "1.2.3.4:1234" or "[::1]:1234"
                if (candidate.StartsWith('[') && candidate.Contains(']'))
                {
                    var end = candidate.IndexOf(']');
                    candidate = candidate[1..end];
                }
                else if (candidate.Count(c => c == ':') == 1)
                {
                    candidate = candidate.Split(':')[0];
                }

                if (IPAddress.TryParse(candidate, out var parsed))
                {
                    return NormalizeIp(parsed);
                }
            }

            return null;
        }

        private static string NormalizeIp(IPAddress address)
        {
            // Map IPv4-mapped IPv6 (::ffff:192.168.1.1) to plain IPv4 for readable emails.
            if (address.IsIPv4MappedToIPv6)
            {
                address = address.MapToIPv4();
            }

            // Loopback is fine to show — useful when testing locally.
            return address.ToString();
        }
    }
}
