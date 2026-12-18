using System.Text.RegularExpressions;

namespace Upstart.Services.Platform.Yuta
{
    /// <summary>
    /// Light cleanup so broken / informal English still hits the intent gate.
    /// Does not invent meaning — only spelling, slang, and spacing fixes.
    /// </summary>
    public static class YutaSpeechNormalizer
    {
        private static readonly (Regex Pattern, string Replacement)[] Replacements =
        {
            (Word(@"\bu\b"), "you"),
            (Word(@"\bur\b"), "your"),
            (Word(@"\br\s+u\b"), "are you"),
            (Word(@"\bhow\s+r\s+u\b"), "how are you"),
            (Word(@"\br\s+thr\b|\br\s+der\b"), "are there"),
            (Word(@"\br\b"), "are"),
            (Word(@"\bthr\b|\bder\b|\bthier\b|\bther\b"), "there"),
            (Word(@"\bplz\b|\bpls\b|\bpleasee+\b"), "please"),
            (Word(@"\bwanna\b"), "want to"),
            (Word(@"\bgonna\b"), "going to"),
            (Word(@"\bgimme\b|\bgive\s+me\b"), "get me"),
            (Word(@"\bthx\b|\bthanx\b"), "thanks"),
            (Word(@"\bwot\b|\bwht\b"), "what"),
            (Word(@"\bhwo\b"), "how"),
            (Word(@"\bmeny\b|\bmenny\b|\bmaney\b"), "many"),
            (Word(@"\bhow\s+meny\b|\bhow\s+menny\b"), "how many"),
            (Word(@"\bnmbr\b|\bnobr\b|\bno\s+of\b"), "number of"),
            (Word(@"\bis\s+der\b|\bis\s+thr\b|\bis\s+thier\b"), "is there"),
            (Word(@"\bare\s+der\b|\bare\s+thr\b"), "are there"),
            (Word(@"\bany\s+1\b"), "anyone"),
            (Word(@"\bshud\b|\bshuld\b|\bshouldd+\b"), "should"),
            (Word(@"\bcn\b|\bcna\b"), "can"),
            (Word(@"\bhav\b|\bhve\b|\bhaves\b"), "have"),
            (Word(@"\bdoe+s\b"), "does"),
            (Word(@"\brecomend\b|\brecommand\b|\brecomand\b|\brecommendd+\b"), "recommend"),
            (Word(@"\bsugest\b|\bsuggestt+\b"), "suggest"),
            (Word(@"\bavaliable\b|\bavalable\b|\bavialable\b|\bavialible\b|\bavialble\b|\bavaliabe\b"), "available"),
            (Word(@"\bmenters?\b|\bmentorss+\b|\bmentorr+\b|\bmentorships?\b|\bmentir\b|\bmentar\b"), "mentor"),
            (Word(@"\bvenders?\b|\bvendorss+\b|\bsuppli?ers?\b|\bwhole\s*salers?\b"), "vendor"),
            (Word(@"\bmarkiting\b|\bmarketting\b|\bmarkating\b|\bmarketin\b|\bmarkerting\b|\bagencys?\b"), "marketing"),
            (Word(@"\bcouriors?\b|\bcoruriors?\b|\bcoruriers?\b|\bcuriors?\b|\bcourriers?\b|\blogisitcs\b"), "courier"),
            (Word(@"\bproduts?\b|\bproductss+\b|\bpruducts?\b|\bproucts?\b"), "product"),
            (Word(@"\bordrs?\b|\borderss+\b|\bordres?\b"), "order"),
            (Word(@"\bsesions?\b|\bsessionss+\b|\bsesion\b|\bseassions?\b"), "session"),
            (Word(@"\bbokings?\b|\bbookings+\b|\bbookin\b"), "booking"),
            (Word(@"\bprces?\b|\bpricess+\b|\bprise\b|\bpricingg+\b"), "price"),
            (Word(@"\bstok\b|\bstockk+\b"), "stock"),
            (Word(@"\bverfication\b|\bverifcation\b|\bverifiction\b"), "verification"),
            (Word(@"\bpkrs?\b|\brupees?\b"), "pkr"),
        };

        private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);
        private static readonly Regex TrailingJunk = new(@"[^\w\s?.!,@'""\-]+", RegexOptions.Compiled);

        private static Regex Word(string pattern) =>
            new(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);

        /// <summary>Normalize informal / misspelled user text for intent matching.</summary>
        public static string Normalize(string? message)
        {
            var text = (message ?? string.Empty).Trim();
            if (text.Length == 0)
            {
                return string.Empty;
            }

            text = text.Replace('’', '\'').Replace('‘', '\'');
            text = TrailingJunk.Replace(text, " ");
            foreach (var (pattern, replacement) in Replacements)
            {
                text = pattern.Replace(text, replacement);
            }

            return MultiSpace.Replace(text, " ").Trim();
        }

        /// <summary>
        /// True when the cleaned message still looks like an Upstart question
        /// (so the LLM may interpret broken English instead of hard-refusing).
        /// </summary>
        public static bool LooksPlatformRelated(string? normalized)
        {
            var text = (normalized ?? string.Empty).ToLowerInvariant();
            if (text.Length < 3)
            {
                return false;
            }

            return Regex.IsMatch(
                text,
                @"\b(" +
                @"mentor|vendor|supplier|marketing|courier|product|order|cart|session|booking|" +
                @"stock|price|pricing|package|verify|verification|upstart|marketplace|inventory|" +
                @"connect|recommend|suggest|available|delivery|shipping|payment|invoice|dashboard|" +
                @"message|inquiry|network|entrepreneur|wholesale|perfume|saffron|business" +
                @")\b",
                RegexOptions.IgnoreCase);
        }
    }
}
