namespace Upstart.Services.Search
{
    /// <summary>
    /// Configurable relevance weights. Bound from configuration section <c>SmartSearch:Weights</c>
    /// so ranking can be tuned without code changes.
    /// </summary>
    public class SearchWeights
    {
        public int ExactTitle { get; set; } = 100;
        public int StartsWithTitle { get; set; } = 70;
        public int ContainsTitle { get; set; } = 55;
        public int TokenTitle { get; set; } = 40;
        public int KeywordTag { get; set; } = 30;
        public int Category { get; set; } = 25;
        public int Description { get; set; } = 18;
        public int Attribute { get; set; } = 15;
        public int FuzzyTitle { get; set; } = 45;
        public int FuzzyOther { get; set; } = 20;
        public int BestSellerBonus { get; set; } = 35;
        public int InStockBonus { get; set; } = 5;

        /// <summary>Minimum combined score required to keep a hit when a query is present.</summary>
        public int MinScore { get; set; } = 18;

        /// <summary>Max Damerau-Levenshtein distance accepted for fuzzy title matches (scaled by length).</summary>
        public int MaxFuzzyDistance { get; set; } = 2;
    }

    public class SmartSearchOptions
    {
        public const string SectionName = "SmartSearch";

        public SearchWeights Weights { get; set; } = new();
        public int MaxCandidates { get; set; } = 500;
        public int MaxResults { get; set; } = 100;
        public int MaxSuggestions { get; set; } = 10;
        public int MinQueryLengthForFuzzy { get; set; } = 3;
        public int SuggestionDebounceHintMs { get; set; } = 300;
    }
}
