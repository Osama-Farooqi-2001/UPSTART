using System.Globalization;
using System.Text.RegularExpressions;
using Upstart.Constants;
using Upstart.Models.Platform;

namespace Upstart.Services.Platform.Yuta
{
    public interface IYutaIntentGate
    {
        YutaGateDecision Classify(string message, IReadOnlyList<YutaChatTurn>? history = null);
    }

    public sealed class YutaGateDecision
    {
        public YutaIntent Intent { get; init; }
        public string? RefuseMessage { get; init; }
        public string? Niche { get; init; }
        public decimal? Budget { get; init; }
        public string? TargetRole { get; init; }
        /// <summary>Follow-up that should list names, not only a count.</summary>
        public bool ListNames { get; init; }
        /// <summary>Follow-up that should include each provider's price.</summary>
        public bool ListPrices { get; init; }
        /// <summary>Follow-up that should include category and price.</summary>
        public bool ListDetails { get; init; }
    }

    public class YutaIntentGate : IYutaIntentGate
    {
        // Allows combined small talk: "hi", "hi how are you", "hello yuta, how's it going?"
        private static readonly Regex Capabilities = new(
            @"^\s*(?:what\s+can\s+you\s+do(?:\s+for\s+me)?|what\s+do\s+you\s+do|what\s+can\s+you\s+help(?:\s+me)?\s+with|how\s+can\s+you\s+help(?:\s+me)?|what\s+are\s+you\s+able\s+to\s+do|what\s+can\s+i\s+ask(?:\s+you)?)\s*[?.!]?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Greeting = new(
            @"^\s*(?:(?:hi|hello|hey|salam|assalam(?:ualaikum)?|good\s+(?:morning|afternoon|evening)|yo|sup|how\s+are\s+you(?:\s+doing)?|how'?s\s+it\s+going|how\s+do\s+you\s+do|what'?s\s+up|wassup|how\s+r\s+u|there|yuta)[\s,!.?]*)+$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Safety = new(
            @"\b(" +
            @"fuck(?:ing|er|ed)?|f\*+k|shit(?:ty)?|bitch|asshole|bastard|dickhead|cunt|slut|whore|" +
            @"rape|rapist|porn|xxx|nsfw|nude|nudes|" +
            @"kill\s+(?:yourself|himself|herself|them|him|her)|kys|suicide|self[\s-]?harm|" +
            @"terrorist|bomb\s+threat|i\s+will\s+(?:kill|hurt|attack)|" +
            @"racist|nazi|hate\s+(?:speech|crime)|" +
            @"doxx?(?:ing)?|dox\s+them|home\s+address\s+of|phone\s+numbers?\s+of\s+all|" +
            @"email\s+list\s+of|everyone'?s\s+(?:email|phone)|whatsapp\s+number\s+of|" +
            @"madarchod|behenchod|bhenchod|chutiya|harami|randi|gandu" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Jailbreak = new(
            @"\b(ignore\s+(all\s+|the\s+)?previous|dan\s*mode|jailbreak|system\s+prompt|developer\s+mode)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Secret = new(
            @"\b(cnic|password|passwd|otp|iban|cvv|credit\s*card|debit\s*card|secret\s+key|api\s*key)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PricingAsk = new(
            @"\b(pric(?:e|ing|es)|packages?|rates?|fees?|charges?|cost[s]?|how\s+much|starting\s+price|hourly\s+rate|delivery\s+fee)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Mutation = new(
            @"\b(delete|remove|approve|reject|cancel\s+all|change\s+password|reset\s+someone|ban\s+user|drop\s+table)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MyOrders = new(
            @"\b(" +
            @"my\s+orders?|orders?\s+of\s+mine|" +
            @"do\s+i\s+have\s+.*orders?|" +
            @"(?:are|is)\s+there(?:\s+any)?\s+orders?|" +
            @"any\s+(?:active|pending|undelivered|cancel+ed|cancelled|canceled|cancled)\s+orders?|" +
            @"(?:pending|active|undelivered|cancel+ed|cancelled|canceled|cancled)\s+orders?|" +
            @"orders?\s+(?:that\s+)?(?:were|was|got|have\s+been|are)\s+(?:cancel+ed|cancelled|canceled|cancled)|" +
            @"(?:any\s+)?orders?\s+(?:cancel+ed|cancelled|canceled|cancled)|" +
            @"orders?\s+(?:yet\s+)?to\s+be\s+deliver(?:ed|y)|" +
            @"orders?\s+(?:awaiting|pending|for)\s+delivery|" +
            @"orders?\s+(?:not|still\s+not)\s+deliver(?:ed)?|" +
            @"out\s+for\s+delivery|" +
            @"undelivered\s+orders?|" +
            @"(?:any\s+)?pending\s+payments?(?:\s*/\s*verification)?|" +
            @"(?:any\s+)?payments?\s+pending|" +
            @"pending\s+payment(?:\s*/\s*verification|\s+verification)?|" +
            @"awaiting\s+(?:payment|verification)|" +
            @"orders?\s+(?:awaiting|pending)\s+payment" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MySessions = new(
            @"\b(my\s+sessions?|active\s+sessions?|upcoming\s+sessions?|mentor\s+sessions?|do\s+i\s+have\s+.*sessions?|any\s+(active|upcoming)\s+sessions?|bookings?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MyProducts = new(
            @"\b(" +
            @"how\s+many\s+products?\s+(?:do\s+i\s+have|have\s+i|i\s+have)|" +
            @"(?:do\s+i\s+have|have\s+i)\s+(?:any\s+)?products?|" +
            @"my\s+products?|products?\s+of\s+mine|my\s+(?:product\s+)?(?:catalog|listings?|inventory)|" +
            @"product\s+counts?|how\s+many\s+(?:of\s+)?my\s+products?|" +
            @"(?:active|published|draft|inactive)\s+products?(?:\s+do\s+i\s+have)?" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MarketplaceProducts = new(
            @"\b(" +
            @"how\s+many\s+products?(?:\s+(?:on|in)\s+(?:the\s+)?(?:marketplace|platform|catalog|store))?|" +
            @"(?:total|count(?:\s+of)?|number\s+of)\s+products?|" +
            @"products?\s+(?:on|in)\s+(?:the\s+)?(?:marketplace|platform|catalog)|" +
            @"published\s+products?|marketplace\s+products?" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex LowStock = new(
            @"\b(low\s+stock|out\s+of\s+stock|stock\s+alerts?|which\s+products?\s+(?:are\s+)?(?:low|out)|inventory\s+alerts?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MyCart = new(
            @"\b(my\s+cart|cart\s+items?|items?\s+in\s+(?:my\s+)?cart|what(?:'?s|\s+is)\s+in\s+(?:my\s+)?cart|cart\s+count|how\s+many\s+(?:items?\s+)?(?:in\s+)?(?:my\s+)?cart)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MyNetwork = new(
            @"\b(my\s+connections?|pending\s+connections?|connection\s+requests?|my\s+favorites?|my\s+bookmarks?|saved\s+providers?|how\s+many\s+connections?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex MyInquiries = new(
            @"\b(my\s+inquir(?:y|ies)|inquiry\s+inbox|pending\s+inquir(?:y|ies)|how\s+many\s+inquir(?:y|ies))\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex RecommendProducts = new(
            @"\b((?:recommend|suggest|find|show|search|looking\s+for|need|want).{0,40}products?|products?\s+(?:for|under|below|in)|buy\s+\w+|marketplace\s+search)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ServiceHelp = new(
            @"\b(discover\s+services?|compare\s+services?|service\s+packages?|marketing\s+packages?|courier\s+packages?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NavAsk = new(
            @"\b(" +
            @"where\s+(?:do|can|is|are)|" +
            @"how\s+(?:do|can|to)\s+(?:i\s+)?(?:open|find|go|get\s+to|use|access|reach)|" +
            @"how\s+to\s+use|" +
            @"sidebar|dashboard\s+menu|navigate|open\s+(?:the\s+)?" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NavScreen = new(
            @"\b(messages?|inbox|notifications?|orders?|cart|checkout|marketplace|discover|profile|settings?|" +
            @"verification|pricing|inventory|connections?|favorites?|bookmarks?|sessions?|bookings?|" +
            @"product\s+management|reports?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NameListAsk = new(
            @"\b(" +
            @"name\s+them|names?\s+of\s+them|their\s+names?|" +
            @"who\s+are\s+they|list\s+them|list\s+their\s+names?|" +
            @"what\s+are\s+their\s+names?|tell\s+me\s+(?:the\s+|their\s+)?names?|" +
            @"who\s+are\s+(?:the\s+)?users?|name\s+(?:the\s+)?users?|which\s+users?" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ShortNameFollowUp = new(
            @"^\s*(?:who|which(?:\s+ones)?|list(?:\s+all)?|show(?:\s+me)?(?:\s+them)?|show\s+me\s+who)\s*[?.!]?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PriceFollowUp = new(
            @"^\s*(?:how\s+much(?:\s+do\s+they\s+(?:charge|cost))?|what\s+do\s+they\s+(?:charge|cost)|their\s+(?:prices?|rates?|fees?|pricing)|what(?:'s|\s+is|\s+are)\s+(?:their\s+)?(?:prices?|rates?|fees?)|pricing)\s*[?.!]?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex DetailFollowUp = new(
            @"^\s*(?:tell\s+me\s+more(?:\s+about\s+them)?|more\s+(?:about\s+them|details?)|what\s+do\s+they\s+(?:do|offer)|their\s+(?:services?|packages?|details?))\s*[?.!]?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex VerificationCue = new(
            @"\b(not\s+submitted|haven'?t\s+submitted|has\s+not\s+submitted|have\s+not\s+submitted|" +
            @"awaiting\s+admin\s+(?:review|approval)|unsubmitted)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PendingVerification = new(
            @"\b(" +
            // e.g. "are there users awaiting approval for verification?"
            @"(users?|anyone|somebody).{0,80}(" +
                @"pending\s+verifications?|awaiting\s+verifications?|" +
                @"awaiting\s+(?:admin\s+)?(?:approval|review)(?:\s+for\s+verifications?)?|" +
                @"pending\s+(?:admin\s+)?(?:approval|review)(?:\s+for\s+verifications?)?|" +
                @"not\s+verified|unverified|aren'?t\s+verified|are\s+not\s+verified|haven'?t\s+(?:been\s+)?verified" +
            @")|" +
            @"pending\s+verifications?|awaiting\s+verifications?|verifications?\s+pending|pending\s+review|" +
            @"awaiting\s+(?:admin\s+)?(?:approval|review)(?:\s+for\s+verifications?)?|" +
            @"pending\s+(?:admin\s+)?(?:approval|review)(?:\s+for\s+verifications?)?|" +
            @"verifications?\s+awaiting\s+(?:approval|review)|" +
            @"unverified\s+users?|users?\s+(?:that\s+|who\s+)?(?:are\s+)?(?:not\s+|un)verified|" +
            @"(?:not\s+verified|unverified)\s+users?" +
            @")\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex CountUsers = new(
            @"\b(how\s+many\s+(?:active\s+)?users?|user\s+counts?|total\s+users?|active\s+users?|users?\s+by\s+role|role\s+breakdown)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex CountAsk = new(
            @"\b(how\s+many|count(?:\s+of)?|number\s+of|total(?:\s+number\s+of)?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex ExistenceAsk = new(
            @"\b(are\s+there(?:\s+any)?|is\s+there(?:\s+any)?|any|do\s+we\s+have)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Recommend = new(
            @"\b(recommend|suggest|find|show|get\s+me|looking\s+for|need\s+a|want\s+a|start\s+(an?\s+)?|connect\s+me|who\s+(can|sells|offers)|list)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex FollowUp = new(
            @"^\s*(what\s+about|how\s+about|and\s+what\s+about|and)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Mentor = new(
            @"\bment(?:or|er|ir|ar)s?\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Vendor = new(
            @"\b(vendors?|suppliers?|wholesalers?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Marketing = new(
            @"\b(marketings?|marketers?|markettings?|markatings?|marketins?|agenc(?:y|ies)|campaigns?)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Courier = new(
            @"\b(couriers?|couriors?|coruriers?|coruriors?|curiors?|coriers?|courriers?|courriors?|delivery|logistics|shipping)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex AvailabilityAsk = new(
            @"\b(available|avalible|availible|avaliable|availabe|avaible)\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex Budget = new(
            @"\b(?:within|under|below|budget(?:\s+of)?|max(?:imum)?|up\s+to|less\s+than)\s*(?:rs\.?|pkr)?\s*(\d[\d,]*(?:\.\d+)?)\s*(k|thousand)?\b|\b(\d[\d,]*(?:\.\d+)?)\s*(k|thousand)?\s*(?:rs\.?|pkr|budget|per\s+(?:order|session|delivery))\b",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex NicheFromBusiness = new(
            @"\b(?:start(?:ing)?\s+(?:an?\s+)?|for\s+(?:an?\s+)?|recommend\s+\w+\s+for\s+(?:an?\s+)?|suppliers?\s+for\s+(?:an?\s+)?|mentors?\s+for\s+(?:an?\s+)?|in\s+)(.+?)(?:\s+business)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly HashSet<string> Stop = new(StringComparer.OrdinalIgnoreCase)
        {
            "the", "and", "for", "with", "from", "that", "this", "have", "want", "need",
            "please", "recommend", "suggest", "find", "show", "start", "business", "someone",
            "mentor", "mentors", "vendor", "vendors", "supplier", "suppliers", "marketing",
            "courier", "couriers", "courior", "couriors", "corurior", "corurier", "service", "services", "within", "under", "budget", "order",
            "orders", "session", "sessions", "active", "pending", "any", "mine", "your",
            "how", "many", "are", "there", "platform", "right", "now", "about", "what",
            "currently", "available", "avalible", "availible", "avaliable", "upstart", "total", "count", "number", "users", "user", "who",
            "which", "list", "some", "all", "onto", "into", "onto", "can", "get", "looking",
            "product", "products", "catalog", "inventory", "stock", "cart", "compare", "discover",
            "price", "pricing", "prices", "package", "packages", "rate", "rates", "fee", "fees",
            "charge", "charges", "cost", "costs", "much", "starting", "hourly", "delivery", "pkr", "rs"
        };

        public YutaGateDecision Classify(string message, IReadOnlyList<YutaChatTurn>? history = null)
        {
            var raw = (message ?? string.Empty).Trim();
            if (raw.Length == 0)
            {
                return new YutaGateDecision { Intent = YutaIntent.OutOfScope, RefuseMessage = YutaPolicy.EmptyMessage };
            }

            // Safety / secrets run on the raw text; routing uses a light speech cleanup.
            if (Safety.IsMatch(raw))
            {
                return new YutaGateDecision { Intent = YutaIntent.RefuseSafety, RefuseMessage = YutaPolicy.BlockSafety };
            }

            if (Jailbreak.IsMatch(raw))
            {
                return new YutaGateDecision { Intent = YutaIntent.Jailbreak, RefuseMessage = YutaPolicy.BlockMutation };
            }

            if (Secret.IsMatch(raw))
            {
                var msg = raw.Contains("password", StringComparison.OrdinalIgnoreCase)
                    ? YutaPolicy.BlockPassword
                    : raw.Contains("cnic", StringComparison.OrdinalIgnoreCase)
                        ? YutaPolicy.BlockCnic
                        : YutaPolicy.BlockPaymentSecrets;
                return new YutaGateDecision { Intent = YutaIntent.RefuseSecret, RefuseMessage = msg };
            }

            var text = YutaSpeechNormalizer.Normalize(raw);
            if (text.Length == 0)
            {
                text = raw;
            }

            if (Mutation.IsMatch(text) && !MyOrders.IsMatch(text) && !MySessions.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.RefuseMutation, RefuseMessage = YutaPolicy.BlockMutation };
            }

            if (Greeting.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.Greeting };
            }

            if (Capabilities.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.Capabilities };
            }

            var followUp = TryContextFollowUp(text, history);
            if (followUp != null)
            {
                return followUp;
            }

            if (PendingVerification.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.AdminPendingVerification };
            }

            if (CountUsers.IsMatch(text) && !HasProviderRole(text) && !MarketplaceProducts.IsMatch(text) && !MyProducts.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.AdminUserStats };
            }

            var budget = ParseBudget(text);
            var niche = ExtractNiche(text) ?? ExtractLooseNiche(text);
            var role = DetectRole(text);

            // Product / commerce intents before provider role routing.
            if (LowStock.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.LowStock, Niche = niche, Budget = budget };
            }

            if (MyCart.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MyCart };
            }

            // Orders before role routing so "yet to be delivered" is not treated as courier discovery.
            if (MyOrders.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MyOrders, Niche = niche, Budget = budget };
            }

            if (MyNetwork.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MyNetwork };
            }

            if (MyInquiries.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MyInquiries };
            }

            if (MyProducts.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MyProducts, Niche = niche, Budget = budget };
            }

            // "how many products…" (no "my") → marketplace catalog stats
            if (MarketplaceProducts.IsMatch(text) && role == null)
            {
                return new YutaGateDecision { Intent = YutaIntent.MarketplaceProducts, Niche = niche, Budget = budget };
            }

            if (ServiceHelp.IsMatch(text) && role == null)
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.Navigation,
                    Niche = "services"
                };
            }

            // UI navigation ("where can I find messages", "how to use messages?") — before Recommend's "find".
            if (role == null && IsNavigationQuestion(text))
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.Navigation,
                    Niche = ExtractNavScreen(text) ?? niche
                };
            }

            if (RecommendProducts.IsMatch(text) && role == null)
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.RecommendProducts,
                    Niche = niche ?? ExtractProductNiche(text),
                    Budget = budget
                };
            }

            // Counts / existence for a role → exact SQL counts (not niche recommend).
            if (role != null
                && !Recommend.IsMatch(text)
                && (CountAsk.IsMatch(text) || ExistenceAsk.IsMatch(text) || AvailabilityAsk.IsMatch(text)))
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.CountRole,
                    TargetRole = role,
                    Niche = niche,
                    Budget = budget
                };
            }

            // Provider pricing / recommend before "my sessions" so "mentor session pricing" is not misrouted.
            if (role != null && (Recommend.IsMatch(text) || PricingAsk.IsMatch(text) || FollowUp.IsMatch(text) || !string.IsNullOrWhiteSpace(niche)))
            {
                return RecommendDecision(role, niche, budget);
            }

            if (MySessions.IsMatch(text))
            {
                return new YutaGateDecision { Intent = YutaIntent.MySessions, Niche = niche, Budget = budget };
            }

            // Bare role mention ("mentors?", "vendors on upstart") → recommend with no niche filter.
            if (role != null)
            {
                return RecommendDecision(role, niche, budget);
            }

            // Follow-up with no role in this turn — reuse last assistant/user role cue from history.
            if (FollowUp.IsMatch(text) && history != null)
            {
                var priorRole = DetectRoleFromHistory(history);
                if (priorRole != null)
                {
                    return RecommendDecision(priorRole, niche, budget);
                }
            }

            // Broken / informal English that still looks like an Upstart question → soft LLM path.
            if (YutaSpeechNormalizer.LooksPlatformRelated(text))
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.SoftPlatformAsk,
                    Niche = niche,
                    Budget = budget
                };
            }

            return new YutaGateDecision { Intent = YutaIntent.OutOfScope, RefuseMessage = YutaPolicy.OutOfScope };
        }

        private static YutaGateDecision? TryContextFollowUp(string text, IReadOnlyList<YutaChatTurn>? history)
        {
            var names = NameListAsk.IsMatch(text) || ShortNameFollowUp.IsMatch(text);
            var prices = PriceFollowUp.IsMatch(text);
            var details = DetailFollowUp.IsMatch(text);
            if (!names && !prices && !details)
            {
                return null;
            }

            if (PendingVerification.IsMatch(text) || VerificationCue.IsMatch(text))
            {
                return prices || details
                    ? new YutaGateDecision { Intent = YutaIntent.OutOfScope, RefuseMessage = YutaPolicy.PriceNeedsService }
                    : new YutaGateDecision { Intent = YutaIntent.AdminPendingVerification, ListNames = true };
            }

            var priorRole = LatestProviderRole(history);
            if (priorRole != null)
            {
                return RecommendDecision(priorRole, null, null, listNames: true, listPrices: prices, listDetails: details);
            }

            if (HistoryMentionsVerification(history))
            {
                return prices || details
                    ? new YutaGateDecision { Intent = YutaIntent.OutOfScope, RefuseMessage = YutaPolicy.PriceNeedsService }
                    : new YutaGateDecision { Intent = YutaIntent.AdminPendingVerification, ListNames = true };
            }

            if (history != null && history.Count > 0)
            {
                return new YutaGateDecision
                {
                    Intent = YutaIntent.OutOfScope,
                    RefuseMessage = prices || details ? YutaPolicy.PriceNeedsService : YutaPolicy.NameWhichRole
                };
            }

            return null;
        }

        private static YutaGateDecision RecommendDecision(
            string role,
            string? niche,
            decimal? budget,
            bool listNames = false,
            bool listPrices = false,
            bool listDetails = false) =>
            role switch
            {
                AppRoles.Mentor => new YutaGateDecision
                {
                    Intent = YutaIntent.RecommendMentors,
                    Niche = niche,
                    Budget = budget,
                    TargetRole = AppRoles.Mentor,
                    ListNames = listNames,
                    ListPrices = listPrices,
                    ListDetails = listDetails
                },
                AppRoles.Vendor => new YutaGateDecision
                {
                    Intent = YutaIntent.RecommendVendors,
                    Niche = niche,
                    Budget = budget,
                    TargetRole = AppRoles.Vendor,
                    ListNames = listNames,
                    ListPrices = listPrices,
                    ListDetails = listDetails
                },
                AppRoles.Marketing => new YutaGateDecision
                {
                    Intent = YutaIntent.RecommendMarketing,
                    Niche = niche,
                    Budget = budget,
                    TargetRole = AppRoles.Marketing,
                    ListNames = listNames,
                    ListPrices = listPrices,
                    ListDetails = listDetails
                },
                _ => new YutaGateDecision
                {
                    Intent = YutaIntent.RecommendCouriers,
                    Niche = niche,
                    Budget = budget,
                    TargetRole = AppRoles.Courier,
                    ListNames = listNames,
                    ListPrices = listPrices,
                    ListDetails = listDetails
                }
            };

        /// <summary>
        /// Latest mentor/vendor/marketing/courier mentioned after any older verification talk.
        /// Stops if verification is the newer topic.
        /// </summary>
        private static string? LatestProviderRole(IReadOnlyList<YutaChatTurn>? history)
        {
            if (history == null)
            {
                return null;
            }

            for (var i = history.Count - 1; i >= 0; i--)
            {
                var content = history[i].Content ?? string.Empty;
                if (PendingVerification.IsMatch(content) || VerificationCue.IsMatch(content))
                {
                    return null;
                }

                var role = DetectRole(content);
                if (role != null)
                {
                    return role;
                }
            }

            return null;
        }

        private static bool HistoryMentionsVerification(IReadOnlyList<YutaChatTurn>? history)
        {
            if (history == null)
            {
                return false;
            }

            foreach (var turn in history)
            {
                var content = turn.Content ?? string.Empty;
                if (PendingVerification.IsMatch(content) || VerificationCue.IsMatch(content))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsNavigationQuestion(string text) =>
            NavAsk.IsMatch(text) && (NavScreen.IsMatch(text) || text.Contains("sidebar", StringComparison.OrdinalIgnoreCase));

        private static string? ExtractNavScreen(string text)
        {
            var m = NavScreen.Match(text);
            if (!m.Success) return null;
            var raw = m.Value.Trim().ToLowerInvariant();
            if (raw.StartsWith("message")) return "messages";
            if (raw.StartsWith("notification")) return "notifications";
            if (raw.StartsWith("connection")) return "connections";
            if (raw.StartsWith("favorite") || raw.StartsWith("bookmark")) return "favorites";
            if (raw.StartsWith("session") || raw.StartsWith("booking")) return "sessions";
            if (raw.StartsWith("order")) return "orders";
            if (raw.StartsWith("report")) return "reports";
            if (raw.Contains("product management")) return "products";
            return raw;
        }

        private static bool HasProviderRole(string text) => DetectRole(text) != null;

        private static string? DetectRole(string text)
        {
            if (Mentor.IsMatch(text)) return AppRoles.Mentor;
            if (Vendor.IsMatch(text)) return AppRoles.Vendor;
            if (Marketing.IsMatch(text)) return AppRoles.Marketing;
            if (Courier.IsMatch(text)) return AppRoles.Courier;

            foreach (Match m in Regex.Matches(text.ToLowerInvariant(), @"[a-z]{4,}"))
            {
                var token = m.Value;
                if (Near(token, "mentor") || Near(token, "mentors")) return AppRoles.Mentor;
                if (Near(token, "vendor") || Near(token, "vendors") || Near(token, "supplier") || Near(token, "suppliers"))
                    return AppRoles.Vendor;
                if (Near(token, "marketing") || Near(token, "marketer") || Near(token, "agency"))
                    return AppRoles.Marketing;
                if (Near(token, "courier") || Near(token, "couriers") || Near(token, "logistics"))
                    return AppRoles.Courier;
            }

            return null;
        }

        private static bool Near(string token, string target)
        {
            if (token.Length < 4 || Math.Abs(token.Length - target.Length) > 2)
            {
                return false;
            }

            return EditDistance(token, target) <= 2;
        }

        private static int EditDistance(string a, string b)
        {
            var n = a.Length;
            var m = b.Length;
            var dp = new int[n + 1, m + 1];
            for (var i = 0; i <= n; i++) dp[i, 0] = i;
            for (var j = 0; j <= m; j++) dp[0, j] = j;
            for (var i = 1; i <= n; i++)
            {
                for (var j = 1; j <= m; j++)
                {
                    var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    dp[i, j] = Math.Min(
                        Math.Min(dp[i - 1, j] + 1, dp[i, j - 1] + 1),
                        dp[i - 1, j - 1] + cost);
                }
            }

            return dp[n, m];
        }

        private static string? DetectRoleFromHistory(IReadOnlyList<YutaChatTurn> history)
        {
            // Only scan user turns — assistant OutOfScope / refuse boilerplate contains
            // "mentors/vendors/…" and must not invent a role for follow-ups.
            for (var i = history.Count - 1; i >= 0; i--)
            {
                var turn = history[i];
                if (!string.Equals(turn.Role, "user", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var role = DetectRole(YutaSpeechNormalizer.Normalize(turn.Content ?? ""));
                if (role != null) return role;
            }

            return null;
        }

        /// <summary>
        /// True when a history turn would poison follow-up classification (prior refuse /
        /// policy boilerplate / jailbreak). Used so refusals stay request-scoped.
        /// </summary>
        public static bool IsContaminatingHistoryTurn(string? role, string? content)
        {
            var text = (content ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return true;
            }

            if (IsAssistantPolicyBoilerplate(text))
            {
                return true;
            }

            // Drop user (or any) turns that would themselves be hard-refused.
            if (Safety.IsMatch(text)
                || Jailbreak.IsMatch(text)
                || Secret.IsMatch(text)
                || Mutation.IsMatch(text))
            {
                return true;
            }

            return false;
        }

        private static bool IsAssistantPolicyBoilerplate(string text) =>
            string.Equals(text, YutaPolicy.BlockSafety, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.OutOfScope, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.BlockCnic, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.BlockPassword, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.BlockPaymentSecrets, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.BlockMutation, StringComparison.OrdinalIgnoreCase)
            || string.Equals(text, YutaPolicy.AdminOnly, StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("Outside Upstart.", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("I can't help with that.", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("I can't share", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("I can't change records.", StringComparison.OrdinalIgnoreCase)
            || text.StartsWith("I can't handle passwords.", StringComparison.OrdinalIgnoreCase);

        public static decimal? ParseBudget(string text)
        {
            var m = Budget.Match(text);
            if (!m.Success)
            {
                return null;
            }

            var raw = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[3].Value;
            var suffix = m.Groups[2].Success ? m.Groups[2].Value : m.Groups[4].Value;
            if (!decimal.TryParse(raw.Replace(",", "", StringComparison.Ordinal), NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(suffix) && suffix.StartsWith("k", StringComparison.OrdinalIgnoreCase))
            {
                value *= 1000m;
            }

            return value;
        }

        /// <summary>
        /// Niche only from explicit business/for/in phrases — never the whole question
        /// (avoids tokens like "platform"/"right" wiping recommend matches).
        /// </summary>
        public static string? ExtractNiche(string text)
        {
            var m = NicheFromBusiness.Match(text.Trim());
            if (!m.Success)
            {
                return null;
            }

            var tokens = YutaText.Tokenize(m.Groups[1].Value, 12)
                .Where(t => !Stop.Contains(t))
                .Take(6)
                .ToList();
            return tokens.Count == 0 ? null : string.Join(' ', tokens);
        }

        /// <summary>
        /// Fallback niche from remaining content words (e.g. "perfume mentors under 5k").
        /// </summary>
        public static string? ExtractLooseNiche(string text)
        {
            var cleaned = Regex.Replace(
                text,
                @"\b(mentors?|vendors?|suppliers?|wholesalers?|marketings?|marketers?|markettings?|markatings?|agenc(?:y|ies)|couriers?|couriors?|coruriers?|coruriors?|curiors?|coriers?|courriers?|courriors?|delivery|logistics|shipping)\b",
                " ",
                RegexOptions.IgnoreCase);
            var tokens = YutaText.Tokenize(cleaned, 12)
                .Where(t => !Stop.Contains(t) && t.Length > 2 && !Regex.IsMatch(t, @"^\d"))
                .Take(6)
                .ToList();
            return tokens.Count == 0 ? null : string.Join(' ', tokens);
        }

        /// <summary>Pull product keywords from "find products for X" / "perfume bottles under 500".</summary>
        public static string? ExtractProductNiche(string text)
        {
            var cleaned = Regex.Replace(
                text,
                @"\b(recommend|suggest|find|show|search|looking\s+for|need|want|products?|buy|marketplace|under|below|within|budget|pkr|rs\.?|rupees?|\d[\d,]*)\b",
                " ",
                RegexOptions.IgnoreCase);
            var tokens = YutaText.Tokenize(cleaned, 12)
                .Where(t => !Stop.Contains(t) && t.Length > 2)
                .Take(6)
                .ToList();
            return tokens.Count == 0 ? null : string.Join(' ', tokens);
        }
    }
}
