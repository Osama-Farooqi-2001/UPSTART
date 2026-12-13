using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models.Platform;
using Upstart.Services.Platform;
using Upstart.Services.Search;
using Upstart.Services.Search.Providers;
using Xunit;

namespace Upstart.Tests
{
    public class ServiceDiscoveryServiceTests
    {
        private static AppDbContext CreateDb() =>
            new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options);

        private static IUniversalSearchEngine Engine(AppDbContext db) =>
            new UniversalSearchEngine(
                Array.Empty<ISearchEntityProvider>(),
                Options.Create(new SmartSearchOptions()));

        private static ServiceDiscoveryService Svc(AppDbContext db) =>
            new(db, Engine(db));

        private static async Task SeedUserAsync(AppDbContext db, string id, string name, bool active = true)
        {
            db.Users.Add(new ApplicationUser
            {
                Id = id,
                UserName = $"{id}@test.local",
                Email = $"{id}@test.local",
                NormalizedEmail = $"{id}@test.local".ToUpperInvariant(),
                NormalizedUserName = $"{id}@test.local".ToUpperInvariant(),
                FirstName = name,
                LastName = "Provider",
                IsActive = active,
                EmailConfirmed = true
            });
            await db.SaveChangesAsync();
        }

        private static ServiceOffering Offering(
            string userId,
            string role,
            string title,
            decimal basePrice,
            bool draft = false,
            bool active = true,
            string category = "General",
            params (string Tier, decimal Price, int Days, string Features)[] tiers)
        {
            var o = new ServiceOffering
            {
                UserId = userId,
                Role = role,
                Title = title,
                Description = $"{title} description",
                Category = category,
                BasePrice = basePrice,
                PriceUnit = "package",
                IsActive = active,
                SavedAsDraft = draft,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            foreach (var t in tiers)
            {
                o.PricingTiers.Add(new ServicePricingTier
                {
                    TierName = t.Tier,
                    Description = $"{t.Tier} tier",
                    Price = t.Price,
                    DeliveryDays = t.Days,
                    FeaturesJson = t.Features
                });
            }

            return o;
        }

        [Fact]
        public async Task Discover_Returns_Marketing_And_Courier_Only()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "MarketCo");
            await SeedUserAsync(db, "c1", "ShipFast");
            await SeedUserAsync(db, "v1", "VendorX");

            db.ServiceOfferings.Add(Offering(
                "m1", AppRoles.Marketing, "SEO Starter", 5000, draft: false,
                tiers: [("Basic", 5000, 7, "[\"SEO audit\",\"Content creation\"]")]));
            db.ServiceOfferings.Add(Offering(
                "c1", AppRoles.Courier, "City Express", 800, draft: false,
                tiers: [("Same Day", 800, 1, "[\"Tracking\",\"Pickup\"]")]));
            db.ServiceOfferings.Add(Offering(
                "v1", AppRoles.Vendor, "Product Bundle", 100, draft: false,
                tiers: [("Box", 100, 3, "[\"Widget\"]")]));
            await db.SaveChangesAsync();

            var result = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery { Take = 50 });

            Assert.Equal(2, result.Total);
            Assert.All(result.Items, i =>
                Assert.True(
                    i.ServiceType is ServiceCompareCategories.Marketing or ServiceCompareCategories.Courier));
            Assert.DoesNotContain(result.Items, i => i.ProviderUserId == "v1");
        }

        [Fact]
        public async Task Discover_Excludes_Draft_Inactive_And_Inactive_Users()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "Live");
            await SeedUserAsync(db, "m2", "Drafty");
            await SeedUserAsync(db, "m3", "Gone", active: false);

            db.ServiceOfferings.Add(Offering("m1", AppRoles.Marketing, "Live Pack", 1000, draft: false,
                tiers: [("A", 1000, 5, "[\"SEO\"]")]));
            db.ServiceOfferings.Add(Offering("m2", AppRoles.Marketing, "Draft Pack", 2000, draft: true,
                tiers: [("A", 2000, 5, "[\"SEO\"]")]));
            db.ServiceOfferings.Add(Offering("m3", AppRoles.Marketing, "Inactive User Pack", 3000, draft: false,
                tiers: [("A", 3000, 5, "[\"SEO\"]")]));
            await db.SaveChangesAsync();

            var result = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery { ServiceType = "Marketing" });
            Assert.Single(result.Items);
            Assert.Equal("m1", result.Items[0].ProviderUserId);
        }

        [Fact]
        public async Task Discover_Filters_By_Price_And_Search()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "Alpha Agency");
            await SeedUserAsync(db, "m2", "Beta Agency");

            db.ServiceOfferings.Add(Offering("m1", AppRoles.Marketing, "Social Blast", 15000, draft: false,
                category: "Social",
                tiers: [("Pro", 15000, 14, "[\"Social media management\"]")]));
            db.ServiceOfferings.Add(Offering("m2", AppRoles.Marketing, "SEO Lite", 4000, draft: false,
                category: "SEO",
                tiers: [("Lite", 4000, 7, "[\"SEO services\"]")]));
            await db.SaveChangesAsync();

            var priced = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery
            {
                ServiceType = "Marketing",
                MaxPrice = 5000
            });
            Assert.Single(priced.Items);
            Assert.Contains("SEO", priced.Items[0].PackageName, StringComparison.OrdinalIgnoreCase);

            var searched = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery
            {
                ServiceType = "Marketing",
                Search = "Alpha"
            });
            Assert.Single(searched.Items);
            Assert.Equal("m1", searched.Items[0].ProviderUserId);
        }

        [Fact]
        public async Task Compare_Allows_Up_To_Three_Same_Category()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "A");
            await SeedUserAsync(db, "m2", "B");
            await SeedUserAsync(db, "m3", "C");

            db.ServiceOfferings.Add(Offering("m1", AppRoles.Marketing, "Pack A", 3000, draft: false,
                tiers: [("T", 3000, 5, "[\"SEO\"]")]));
            db.ServiceOfferings.Add(Offering("m2", AppRoles.Marketing, "Pack B", 5000, draft: false,
                tiers: [("T", 5000, 7, "[\"Content creation\"]")]));
            db.ServiceOfferings.Add(Offering("m3", AppRoles.Marketing, "Pack C", 8000, draft: false,
                tiers: [("T", 8000, 10, "[\"Ads\"]")]));
            await db.SaveChangesAsync();

            var discovered = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery { ServiceType = "Marketing" });
            var keys = discovered.Items.Select(i => i.PackageKey).Take(3).ToList();
            Assert.Equal(3, keys.Count);

            var compared = await Svc(db).CompareAsync(new ComparePackagesRequest
            {
                ServiceType = "Marketing",
                PackageKeys = keys
            });

            Assert.Equal(3, compared.Packages.Count);
            Assert.Equal(keys[0], compared.LowestPricePackageKey);
            Assert.Contains("lowest", compared.Summary!, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("not automatically the best", compared.Summary!, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Compare_Rejects_Fourth_And_Mixed_Categories()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "M1");
            await SeedUserAsync(db, "m2", "M2");
            await SeedUserAsync(db, "m3", "M3");
            await SeedUserAsync(db, "m4", "M4");
            await SeedUserAsync(db, "c1", "C1");

            for (var i = 1; i <= 4; i++)
            {
                db.ServiceOfferings.Add(Offering($"m{i}", AppRoles.Marketing, $"M{i}", i * 1000m, draft: false,
                    tiers: [("T", i * 1000m, 5, "[\"SEO\"]")]));
            }

            db.ServiceOfferings.Add(Offering("c1", AppRoles.Courier, "Courier Pack", 900, draft: false,
                tiers: [("T", 900, 2, "[\"COD\"]")]));
            await db.SaveChangesAsync();

            var marketing = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery { ServiceType = "Marketing" });
            var courier = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery { ServiceType = "Courier" });
            var mKeys = marketing.Items.Select(i => i.PackageKey).ToList();
            var cKey = courier.Items[0].PackageKey;

            var tooMany = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Svc(db).CompareAsync(new ComparePackagesRequest
                {
                    ServiceType = "Marketing",
                    PackageKeys = mKeys.Take(4).ToList()
                }));
            Assert.Contains("at most 3", tooMany.Message, StringComparison.OrdinalIgnoreCase);

            var mixed = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Svc(db).CompareAsync(new ComparePackagesRequest
                {
                    ServiceType = "Marketing",
                    PackageKeys = [mKeys[0], cKey]
                }));
            Assert.Contains("not found", mixed.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Compare_Rejects_Mentor_And_Product_Categories()
        {
            await using var db = CreateDb();
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                Svc(db).CompareAsync(new ComparePackagesRequest
                {
                    ServiceType = "Mentor",
                    PackageKeys = ["tier:1"]
                }));
            Assert.Contains("Marketing or Courier", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Discover_Finds_Packages_By_City()
        {
            await using var db = CreateDb();
            await SeedUserAsync(db, "m1", "Lahore Agency");
            await SeedUserAsync(db, "m2", "Karachi Agency");

            db.SetupMarketingMaster.Add(new Upstart.Entities.Providers.SetupMarketingMaster
            {
                UserId = "m1",
                AgencyName = "Lahore Agency",
                PrimaryCategory = "Digital",
                City = "Lahore",
                IsActive = true,
                IsSearchable = true
            });
            db.SetupMarketingMaster.Add(new Upstart.Entities.Providers.SetupMarketingMaster
            {
                UserId = "m2",
                AgencyName = "Karachi Agency",
                PrimaryCategory = "Digital",
                City = "Karachi",
                IsActive = true,
                IsSearchable = true
            });

            db.ServiceOfferings.Add(Offering("m1", AppRoles.Marketing, "Lahore SEO", 4000, draft: false,
                tiers: [("T", 4000, 5, "[\"SEO\"]")]));
            db.ServiceOfferings.Add(Offering("m2", AppRoles.Marketing, "Karachi Ads", 6000, draft: false,
                tiers: [("T", 6000, 5, "[\"Ads\"]")]));
            await db.SaveChangesAsync();

            var byFilter = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery
            {
                ServiceType = "Marketing",
                City = "Lahore"
            });
            Assert.Single(byFilter.Items);
            Assert.Equal("m1", byFilter.Items[0].ProviderUserId);
            Assert.Contains(byFilter.Cities, c => c.Equals("Lahore", StringComparison.OrdinalIgnoreCase));

            var bySearch = await Svc(db).DiscoverAsync(new ServiceDiscoveryQuery
            {
                ServiceType = "Marketing",
                Search = "Karachi"
            });
            Assert.Single(bySearch.Items);
            Assert.Equal("m2", bySearch.Items[0].ProviderUserId);
        }
    }
}
