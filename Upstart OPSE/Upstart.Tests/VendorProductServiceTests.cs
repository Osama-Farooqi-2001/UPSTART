using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public class VendorProductServiceTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        private static void SeedRole(AppDbContext db, string userId, string role)
        {
            db.SetupPlatformMaster.Add(new SetupPlatformMaster
            {
                UserId = userId,
                UserName = userId,
                RoleId = role,
                RoleName = role,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = "test",
                ConcurrencyStamp = Guid.NewGuid().ToString()
            });
        }

        private sealed class StubRoleService : IRoleService
        {
            private readonly Dictionary<string, string> _roles;
            public StubRoleService(Dictionary<string, string> roles) => _roles = roles;
            public Task<string> GetUserRoleAsync(string userId) =>
                Task.FromResult(_roles.TryGetValue(userId, out var role) ? role : string.Empty);
            public Task<bool> IsSuperAdminAsync(string userId) => Task.FromResult(false);
            public bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId) => false;
            public string GetDashboardRoute(string role) => "/";
        }

        private static (AppDbContext db, VendorProductService vendorSvc, MarketplaceService marketSvc) CreateServices(
            string vendorA = "vendor-a",
            string vendorB = "vendor-b",
            string admin = "admin-1")
        {
            var db = CreateContext();
            SeedRole(db, vendorA, AppRoles.Vendor);
            SeedRole(db, vendorB, AppRoles.Vendor);
            SeedRole(db, admin, AppRoles.Admin);
            db.MarketplaceProductCategories.Add(new MarketplaceProductCategory { Name = "Electronics", IsActive = true, Slug = "electronics" });
            db.SaveChanges();

            var roles = new StubRoleService(new Dictionary<string, string>
            {
                [vendorA] = AppRoles.Vendor,
                [vendorB] = AppRoles.Vendor,
                [admin] = AppRoles.Admin
            });
            var alerts = new NoopStockAlertService();
            var engine = new Upstart.Services.Search.UniversalSearchEngine(
                new Upstart.Services.Search.ISearchEntityProvider[]
                {
                    new Upstart.Services.Search.Providers.ProductSearchEntityProvider(db),
                    new Upstart.Services.Search.Providers.CategorySearchEntityProvider(db)
                },
                Microsoft.Extensions.Options.Options.Create(new Upstart.Services.Search.SmartSearchOptions()));
            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
            var vendorSvc = new VendorProductService(db, roles, alerts, engine, config);
            var marketSvc = new MarketplaceService(db, roles, alerts, engine, config);
            return (db, vendorSvc, marketSvc);
        }

        private sealed class NoopStockAlertService : IStockAlertService
        {
            public Task EvaluateAfterStockChangeAsync(MarketplaceItem product, CancellationToken cancellationToken = default) =>
                Task.CompletedTask;
        }

        private static UpsertVendorProductRequest SampleRequest(int categoryId, string name = "Test Product") => new()
        {
            Name = name,
            CategoryId = categoryId,
            Price = 100m,
            SalePrice = 80m,
            CostPrice = 40m,
            CurrentQuantity = 20,
            InitialQuantity = 20,
            StockThreshold = 10,
            ShortDescription = "Short",
            Description = "Full description"
        };

        [Fact]
        public async Task Vendor_Cannot_Access_Another_Vendors_Product()
        {
            var (db, svc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await svc.CreateAsync("vendor-a", SampleRequest(catId));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                svc.GetAsync("vendor-b", created.Id));
        }

        [Fact]
        public async Task Draft_Not_Visible_On_Public_Catalog_Until_Published()
        {
            var (db, vendorSvc, marketSvc) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await vendorSvc.CreateAsync("vendor-a", SampleRequest(catId));

            // Attach a fake image so submit can proceed
            db.InventoryImages.Add(new InventoryImage
            {
                ProductId = created.Id,
                ImageUrl = "/uploads/marketplace/test.jpg",
                SortOrder = 0,
                IsFeatured = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var publicBefore = await marketSvc.ListItemsAsync(null, null);
            Assert.DoesNotContain(publicBefore, p => p.Id == created.Id);

            await vendorSvc.SubmitForApprovalAsync("vendor-a", created.Id);
            await vendorSvc.ApproveAsync("admin-1", created.Id, autoPublish: true);

            var publicAfter = await marketSvc.ListItemsAsync(null, null);
            Assert.Contains(publicAfter, p => p.Id == created.Id && p.Status == ProductStatuses.Published);
        }

        [Fact]
        public async Task CostPrice_Not_Exposed_On_Public_Marketplace_Dto()
        {
            var (db, vendorSvc, marketSvc) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await vendorSvc.CreateAsync("vendor-a", SampleRequest(catId));
            db.InventoryImages.Add(new InventoryImage
            {
                ProductId = created.Id,
                ImageUrl = "/uploads/marketplace/test.jpg",
                SortOrder = 0,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await vendorSvc.SubmitForApprovalAsync("vendor-a", created.Id);
            await vendorSvc.ApproveAsync("admin-1", created.Id, autoPublish: true);

            var vendorView = await vendorSvc.GetAsync("vendor-a", created.Id);
            Assert.Equal(40m, vendorView!.CostPrice);

            var publicItem = await marketSvc.GetByIdAsync(created.Id);
            Assert.NotNull(publicItem);
            // MarketplaceItemDto has no CostPrice — wholesale may exist but cost must stay vendor-only
            Assert.Null(typeof(MarketplaceItemDto).GetProperty("CostPrice"));
        }

        [Fact]
        public async Task Stock_Adjust_Rejects_Negative_Without_Backorders()
        {
            var (db, svc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await svc.CreateAsync("vendor-a", SampleRequest(catId));

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                svc.AdjustInventoryAsync("vendor-a", new TypedInventoryAdjustRequest
                {
                    ProductId = created.Id,
                    MovementType = InventoryMovementTypes.Remove,
                    Quantity = 999,
                    Reason = "Shrink"
                }));
        }

        [Fact]
        public async Task Stock_Concurrency_Conflict_When_RowVersion_Mismatch()
        {
            var (db, svc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await svc.CreateAsync("vendor-a", SampleRequest(catId));

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                svc.AdjustInventoryAsync("vendor-a", new TypedInventoryAdjustRequest
                {
                    ProductId = created.Id,
                    MovementType = InventoryMovementTypes.Add,
                    Quantity = 1,
                    Reason = "Restock",
                    RowVersion = Convert.ToBase64String(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 })
                }));
        }

        [Fact]
        public async Task Reject_Requires_Reason_And_Keeps_Off_Public_Catalog()
        {
            var (db, vendorSvc, marketSvc) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await vendorSvc.CreateAsync("vendor-a", SampleRequest(catId));
            db.InventoryImages.Add(new InventoryImage
            {
                ProductId = created.Id,
                ImageUrl = "/uploads/marketplace/test.jpg",
                SortOrder = 0,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await vendorSvc.SubmitForApprovalAsync("vendor-a", created.Id);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                vendorSvc.RejectAsync("admin-1", created.Id, "  "));

            var rejected = await vendorSvc.RejectAsync("admin-1", created.Id, "Incomplete images");
            Assert.Equal(ProductStatuses.Rejected, rejected.Status);

            var publicItems = await marketSvc.ListItemsAsync(null, null);
            Assert.DoesNotContain(publicItems, p => p.Id == created.Id);
        }

        [Fact]
        public async Task Sku_Unique_Per_Vendor()
        {
            var (db, svc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var req = SampleRequest(catId);
            req.Sku = "SKU-1";
            await svc.CreateAsync("vendor-a", req);

            var dup = SampleRequest(catId, "Other");
            dup.Sku = "SKU-1";
            await Assert.ThrowsAsync<InvalidOperationException>(() => svc.CreateAsync("vendor-a", dup));

            // Same SKU allowed for different vendor
            var other = await svc.CreateAsync("vendor-b", dup);
            Assert.Equal("SKU-1", other.Sku);
        }

        [Fact]
        public async Task Dashboard_Summary_Scoped_To_Vendor()
        {
            var (db, svc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            await svc.CreateAsync("vendor-a", SampleRequest(catId, "A1"));
            await svc.CreateAsync("vendor-a", SampleRequest(catId, "A2"));
            await svc.CreateAsync("vendor-b", SampleRequest(catId, "B1"));

            var summary = await svc.GetDashboardSummaryAsync("vendor-a");
            Assert.Equal(2, summary.TotalProducts);
            Assert.Equal(2, summary.DraftProducts);
        }

        [Fact]
        public async Task Vendor_And_Admin_Can_Activate_And_Deactivate_Published_Product()
        {
            var (db, vendorSvc, marketSvc) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await vendorSvc.CreateAsync("vendor-a", SampleRequest(catId, "Toggle Me"));
            db.InventoryImages.Add(new InventoryImage
            {
                ProductId = created.Id,
                ImageUrl = "/uploads/marketplace/test.jpg",
                SortOrder = 0,
                IsFeatured = true,
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            await vendorSvc.SubmitForApprovalAsync("vendor-a", created.Id);
            await vendorSvc.ApproveAsync("admin-1", created.Id, autoPublish: true);

            var live = await marketSvc.ListItemsAsync(null, null);
            Assert.Contains(live, p => p.Id == created.Id && p.IsActive);

            await vendorSvc.ActivateAsync("vendor-a", created.Id, active: false);
            var afterVendorOff = await marketSvc.ListItemsAsync(null, null);
            Assert.DoesNotContain(afterVendorOff, p => p.Id == created.Id);

            var stored = await db.MarketplaceItems.AsNoTracking().FirstAsync(i => i.Id == created.Id);
            Assert.False(stored.IsActive);
            Assert.Equal(ProductStatuses.Inactive, stored.Status);

            await vendorSvc.ActivateAsync("admin-1", created.Id, active: true);
            var afterAdminOn = await marketSvc.ListItemsAsync(null, null);
            Assert.Contains(afterAdminOn, p => p.Id == created.Id && p.IsActive);

            stored = await db.MarketplaceItems.AsNoTracking().FirstAsync(i => i.Id == created.Id);
            Assert.True(stored.IsActive);
            Assert.Equal(ProductStatuses.Published, stored.Status);
        }

        [Fact]
        public async Task Draft_Cannot_Be_Activated()
        {
            var (db, vendorSvc, _) = CreateServices();
            var catId = db.MarketplaceProductCategories.First().Id;
            var created = await vendorSvc.CreateAsync("vendor-a", SampleRequest(catId));

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                vendorSvc.ActivateAsync("vendor-a", created.Id, active: true));
            Assert.Contains("approved", ex.Message, StringComparison.OrdinalIgnoreCase);
        }
    }
}
