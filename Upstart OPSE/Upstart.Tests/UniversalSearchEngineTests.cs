using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Services.Search;
using Upstart.Services.Search.Providers;
using Xunit;

namespace Upstart.Tests
{
    public class UniversalSearchEngineTests
    {
        private static AppDbContext CreateDb() =>
            new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options);

        private static IUniversalSearchEngine Engine(AppDbContext db) =>
            new UniversalSearchEngine(
                new ISearchEntityProvider[]
                {
                    new ProductSearchEntityProvider(db),
                    new CategorySearchEntityProvider(db)
                },
                Options.Create(new SmartSearchOptions()));

        private static MarketplaceItem Product(string name, bool bestSeller = false, string? tags = null) => new()
        {
            VendorId = "v1",
            Name = name,
            Price = 100,
            CurrentQuantity = 50,
            InitialQuantity = 50,
            Status = ProductStatuses.Published,
            ApprovalStatus = ProductStatuses.Approved,
            IsActive = true,
            IsBestSeller = bestSeller,
            Tags = tags,
            SearchKeywords = tags,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        [Fact]
        public void Normalizer_Trims_And_Tokenizes()
        {
            var q = SearchQueryNormalizer.Normalize("  Wireless   HEAD  ");
            Assert.Equal("wireless head", q.Normalized);
            Assert.Equal(2, q.Tokens.Count);
        }

        [Fact]
        public void FuzzyMatcher_Tolerates_Typos()
        {
            Assert.True(FuzzyMatcher.IsFuzzyMatch("Headphones", "Headfone", 2));
            Assert.True(FuzzyMatcher.IsFuzzyMatch("Laptop", "Lapotp", 2));
            Assert.True(FuzzyMatcher.Similarity("programming", "programing") > 0.8);
        }

        [Fact]
        public async Task Exact_And_Partial_Product_Search()
        {
            await using var db = CreateDb();
            db.MarketplaceItems.Add(Product("Wireless Headphones"));
            db.MarketplaceItems.Add(Product("USB Cable"));
            await db.SaveChangesAsync();

            var engine = Engine(db);
            var exact = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "Wireless Headphones",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.Contains(exact.Hits, h => h.Title.Contains("Wireless", StringComparison.OrdinalIgnoreCase));

            var partial = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "wireless head",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.Contains(partial.Hits, h => h.Title.Contains("Headphones", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task Misspelled_Product_Name_Still_Matches()
        {
            await using var db = CreateDb();
            db.MarketplaceItems.Add(Product("Headphones"));
            await db.SaveChangesAsync();

            var engine = Engine(db);
            var result = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "Headfone",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.NotEmpty(result.Hits);
            Assert.Contains(result.Hits, h => h.Title.Contains("Headphones", StringComparison.OrdinalIgnoreCase));
        }

        [Fact]
        public async Task Best_Seller_Ranks_Higher_Within_Relevant_Matches()
        {
            await using var db = CreateDb();
            db.MarketplaceItems.Add(Product("Blue Mug", bestSeller: false));
            db.MarketplaceItems.Add(Product("Blue Mug Pro", bestSeller: true));
            await db.SaveChangesAsync();

            var engine = Engine(db);
            var result = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "Blue Mug",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.True(result.Hits.Count >= 2);
            Assert.True(result.Hits[0].IsBestSeller);
        }

        [Fact]
        public async Task Case_And_Spacing_Do_Not_Matter()
        {
            await using var db = CreateDb();
            db.MarketplaceItems.Add(Product("Programming Mentor Kit"));
            await db.SaveChangesAsync();

            var engine = Engine(db);
            var result = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "  PROGRAMMING   mentor ",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.NotEmpty(result.Hits);
        }

        [Fact]
        public async Task No_Match_Returns_Empty()
        {
            await using var db = CreateDb();
            db.MarketplaceItems.Add(Product("Desk Lamp"));
            await db.SaveChangesAsync();

            var engine = Engine(db);
            var result = await engine.SearchAsync(new SmartSearchRequest
            {
                Query = "zzzz-not-a-product",
                EntityTypes = [SearchEntityTypes.Product]
            });
            Assert.Empty(result.Hits);
        }

        [Fact]
        public void RankDocuments_Ignores_Unrelated_Best_Sellers()
        {
            var engine = Engine(CreateDb());
            var docs = new[]
            {
                new SearchableDocument
                {
                    EntityType = SearchEntityTypes.Product,
                    Id = "1",
                    Title = "Orange Juice",
                    IsBestSeller = true
                },
                new SearchableDocument
                {
                    EntityType = SearchEntityTypes.Product,
                    Id = "2",
                    Title = "Wireless Headphones"
                }
            };

            var ranked = engine.RankDocuments(docs, "headphones");
            Assert.Single(ranked);
            Assert.Equal("2", ranked[0].Document.Id);
        }

        [Fact]
        public void RankDocuments_Matches_City_Category_Domain_And_Business_Name()
        {
            var engine = Engine(CreateDb());
            var docs = new[]
            {
                new SearchableDocument
                {
                    EntityType = SearchEntityTypes.Vendor,
                    Id = "v1",
                    Title = "Spice Traders Co",
                    Subtitle = "ali.khan Ali Khan",
                    Category = "Wholesale",
                    Keywords = "saffron perfume Karachi",
                    Location = "Karachi Sindh",
                    Attributes = "vendor Ali Khan"
                },
                new SearchableDocument
                {
                    EntityType = SearchEntityTypes.Mentor,
                    Id = "m1",
                    Title = "Sara Ahmed",
                    Category = "Fashion",
                    Keywords = "mentoring Lahore",
                    Location = "Lahore"
                }
            };

            var byCity = engine.RankDocuments(docs, "Karachi");
            Assert.Contains(byCity, h => h.Document.Id == "v1");

            var byBusiness = engine.RankDocuments(docs, "Spice Traders");
            Assert.Contains(byBusiness, h => h.Document.Id == "v1");

            var byDomain = engine.RankDocuments(docs, "saffron");
            Assert.Contains(byDomain, h => h.Document.Id == "v1");

            var byLastName = engine.RankDocuments(docs, "Ahmed");
            Assert.Contains(byLastName, h => h.Document.Id == "m1");
        }

        [Fact]
        public void SearchDocumentFactory_Prefers_Business_Display_Name()
        {
            var master = new SearchDocumentFactory.MasterSearchFields(
                "Bloom Agency",
                "About",
                "seo ads",
                "retail",
                "retail",
                "Lahore",
                "Lahore",
                "Marketing",
                "Digital",
                null);

            Assert.Equal("Bloom Agency", SearchDocumentFactory.PreferredDisplayName(master, "Noor Fatima"));
            Assert.Contains("Lahore", SearchDocumentFactory.BuildLocation(master, "Model Town"));
            Assert.Contains("Digital", SearchDocumentFactory.BuildKeywords(master, "social", "noor", null, "marketing"));
        }
    }
}
