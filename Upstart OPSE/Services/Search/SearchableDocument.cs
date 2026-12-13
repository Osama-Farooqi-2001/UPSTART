namespace Upstart.Services.Search
{
    /// <summary>
    /// Normalized searchable projection for any entity. New modules register documents via
    /// <see cref="ISearchEntityProvider"/> without changing the scoring core.
    /// </summary>
    public sealed class SearchableDocument
    {
        public string EntityType { get; init; } = string.Empty;
        public string Id { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string? Subtitle { get; init; }
        public string? Description { get; init; }
        public string? Category { get; init; }
        public string? Keywords { get; init; }
        public string? Tags { get; init; }
        public string? Sku { get; init; }
        public string? Brand { get; init; }
        /// <summary>City, coverage areas, and other location text for city-based search.</summary>
        public string? Location { get; init; }
        public string? Attributes { get; init; }
        public bool IsBestSeller { get; init; }
        public bool IsAvailable { get; init; } = true;
        public string? ImageUrl { get; init; }
        public string? NavigateHint { get; init; }
        public object? Payload { get; init; }

        public IEnumerable<(string Field, string? Value, SearchFieldRole Role)> EnumerateFields()
        {
            yield return ("title", Title, SearchFieldRole.Title);
            yield return ("subtitle", Subtitle, SearchFieldRole.Attribute);
            yield return ("sku", Sku, SearchFieldRole.Attribute);
            yield return ("brand", Brand, SearchFieldRole.Attribute);
            yield return ("category", Category, SearchFieldRole.Category);
            yield return ("location", Location, SearchFieldRole.Keyword);
            yield return ("tags", Tags, SearchFieldRole.Keyword);
            yield return ("keywords", Keywords, SearchFieldRole.Keyword);
            yield return ("attributes", Attributes, SearchFieldRole.Attribute);
            yield return ("description", Description, SearchFieldRole.Description);
        }
    }

    public enum SearchFieldRole
    {
        Title,
        Keyword,
        Category,
        Description,
        Attribute
    }

    public sealed class ScoredSearchHit
    {
        public SearchableDocument Document { get; init; } = null!;
        public int Score { get; init; }
        public IReadOnlyList<string> MatchReasons { get; init; } = Array.Empty<string>();
    }

    public sealed class SmartSearchRequest
    {
        public string? Query { get; set; }
        public IReadOnlyList<string>? EntityTypes { get; set; }
        public string? Role { get; set; }
        public string? Category { get; set; }
        public string? Domain { get; set; }
        public int? CategoryId { get; set; }
        public string? ViewerUserId { get; set; }
        public bool IncludeInactive { get; set; }
        public bool AdminScope { get; set; }
        public string? VendorIdScope { get; set; }
        public int Take { get; set; } = 50;
        public int Skip { get; set; }
        public bool SuggestionsOnly { get; set; }
    }

    public sealed class SmartSearchResult
    {
        public string Query { get; init; } = string.Empty;
        public int Total { get; init; }
        public IReadOnlyList<SmartSearchHitDto> Hits { get; init; } = Array.Empty<SmartSearchHitDto>();
        public IReadOnlyList<SmartSearchSuggestionDto> Suggestions { get; init; } = Array.Empty<SmartSearchSuggestionDto>();
    }

    public sealed class SmartSearchHitDto
    {
        public string EntityType { get; init; } = string.Empty;
        public string Id { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public string? Subtitle { get; init; }
        public string? Description { get; init; }
        public string? Category { get; init; }
        public string? ImageUrl { get; init; }
        public bool IsBestSeller { get; init; }
        public bool IsAvailable { get; init; }
        public int Score { get; init; }
        public IReadOnlyList<string> MatchReasons { get; init; } = Array.Empty<string>();
        public string? NavigateHint { get; init; }
    }

    public sealed class SmartSearchSuggestionDto
    {
        public string EntityType { get; init; } = string.Empty;
        public string Id { get; init; } = string.Empty;
        public string Label { get; init; } = string.Empty;
        public string? Category { get; init; }
        public string? ImageUrl { get; init; }
        public bool IsBestSeller { get; init; }
        public string? NavigateHint { get; init; }
        public int Score { get; init; }
    }
}
