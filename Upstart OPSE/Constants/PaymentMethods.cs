namespace Upstart.Constants
{
    /// <summary>Canonical wire values for marketplace / booking order payments.</summary>
    public static class PaymentMethods
    {
        public const string Cod = "COD";
        public const string Ibft = "IBFT";
        public const string Stripe = "Stripe";

        /// <summary>Legacy alias — treated as IBFT (proof upload).</summary>
        public const string ManualProof = "ManualProof";

        public static readonly string[] Allowed =
        {
            Cod,
            Ibft,
            Stripe,
            ManualProof
        };

        public static string Normalize(string? raw)
        {
            var key = (raw ?? string.Empty)
                .Trim().ToLowerInvariant()
                .Replace(" ", "", StringComparison.Ordinal)
                .Replace("_", "", StringComparison.Ordinal)
                .Replace("-", "", StringComparison.Ordinal);

            return key switch
            {
                "cod" or "cash" or "cashondelivery" => Cod,
                "stripe" or "card" or "creditcard" or "debitcard" => Stripe,
                "ibft" or "bank" or "banktransfer" or "transfer" or "manualproof" => Ibft,_ when string.IsNullOrWhiteSpace(key) => Ibft,_ => raw!.Trim()
            };
        }

        public static bool IsAllowed(string? raw)
        {
            var n = Normalize(raw);

            return Allowed.Contains(n, StringComparer.OrdinalIgnoreCase) || string.Equals(n, ManualProof, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Mentor session bookings: IBFT or Card (Stripe) only — never COD.</summary>
        public static readonly string[] AllowedForSessions = { Ibft, Stripe, ManualProof };

        public static bool IsAllowedForSession(string? raw)
        {
            var n = Normalize(raw);

            if (IsCashOnDelivery(n))
            {
                return false;
            }
            return AllowedForSessions.Contains(n, StringComparer.OrdinalIgnoreCase);
        }

        public static string NormalizeForSession(string? raw)
        {
            var n = Normalize(raw);
            if (IsCashOnDelivery(n))
            {
                return Ibft;
            }
            return IsAllowedForSession(n) ? n : Ibft;
        }

        public static bool RequiresProof(string? raw) => string.Equals(Normalize(raw), Ibft, StringComparison.OrdinalIgnoreCase);

        public static bool IsCashOnDelivery(string? raw) => string.Equals(Normalize(raw), Cod, StringComparison.OrdinalIgnoreCase);

        public static bool IsStripe(string? raw) => string.Equals(Normalize(raw), Stripe, StringComparison.OrdinalIgnoreCase);
    }
}
