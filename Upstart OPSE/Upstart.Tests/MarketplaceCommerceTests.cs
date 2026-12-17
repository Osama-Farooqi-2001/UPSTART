using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;
using Upstart.Services.Search;
using Upstart.Services.Search.Providers;
using Xunit;

namespace Upstart.Tests
{
    public class MarketplaceCommerceTests
    {
        private static AppDbContext CreateContext() =>
            new(new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options);

        private sealed class NoopStockAlertService : IStockAlertService
        {
            public Task EvaluateAfterStockChangeAsync(MarketplaceItem product, CancellationToken cancellationToken = default) =>
                Task.CompletedTask;
        }

        private sealed class NoopRoleService : IRoleService
        {
            public Task<string> GetUserRoleAsync(string userId) => Task.FromResult(string.Empty);
            public Task<bool> IsSuperAdminAsync(string userId) => Task.FromResult(false);
            public bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId) => false;
            public string GetDashboardRoute(string role) => "/";
        }

        private sealed class RecordingNotifications : INotificationService
        {
            public List<string> Titles { get; } = new();

            public Task NotifyUsersAsync(IEnumerable<string> userIds, string title, string message, string createdByUserId, string type = "System")
            {
                Titles.Add(title);
                return Task.CompletedTask;
            }

            public Task<List<NotificationListItemDto>> GetUserNotificationsAsync(string userId, bool unreadOnly) => throw new NotImplementedException();
            public Task<int> GetUnreadCountAsync(string userId) => throw new NotImplementedException();
            public Task<NotificationListItemDto?> GetNotificationDetailAsync(string userId, int id) => throw new NotImplementedException();
            public Task MarkAsReadAsync(string userId, int id) => throw new NotImplementedException();
            public Task<PlatformNotification> CreateAdminNotificationAsync(string adminUserId, CreateNotificationRequest request) => throw new NotImplementedException();
            public Task SendProfileCompletionNotificationAsync(string userId) => throw new NotImplementedException();
        }

        private static IUniversalSearchEngine CreateSearchEngine(AppDbContext db)
        {
            var options = Options.Create(new SmartSearchOptions());
            ISearchEntityProvider[] providers =
            [
                new ProductSearchEntityProvider(db),
                new CategorySearchEntityProvider(db)
            ];
            return new UniversalSearchEngine(providers, options);
        }

        private static StockReservationService CreateReservations(AppDbContext db, RecordingNotifications? notifications = null) =>
            new(
                db,
                new NoopStockAlertService(),
                notifications ?? new RecordingNotifications(),
                new ConfigurationBuilder().Build(),
                NullLogger<StockReservationService>.Instance);

        private static MarketplaceItem Product(string name, bool bestSeller = false, int stock = 10, DateTime? created = null) => new()
        {
            VendorId = "vendor-a",
            Name = name,
            Price = 100m,
            CurrentQuantity = stock,
            InitialQuantity = stock,
            Status = ProductStatuses.Published,
            ApprovalStatus = ProductStatuses.Published,
            IsActive = true,
            IsBestSeller = bestSeller,
            CreatedAt = created ?? DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        private static PlatformOrder OrderFor(MarketplaceItem product, int qty, string paymentStatus = "Pending") => new()
        {
            OrderNumber = "ORD-" + Guid.NewGuid().ToString("N")[..10],
            BuyerUserId = "buyer-1",
            ProviderUserId = product.VendorId,
            ProviderRole = "Vendor",
            ListingId = product.Id,
            ListingTitle = product.Name,
            Quantity = qty,
            Status = OrderStatuses.Draft,
            PaymentStatus = paymentStatus,
            LineItems =
            {
                new OrderLineItem { ProductId = product.Id, ProductName = product.Name, Quantity = qty, UnitPrice = 100m, LineTotal = 100m * qty }
            }
        };

        private static async Task<PlatformOrder> ReservedOrderAsync(
            AppDbContext db,
            StockReservationService reservations,
            MarketplaceItem product,
            int qty)
        {
            product.ReservedQuantity += qty;
            var order = OrderFor(product, qty);
            reservations.MarkReserved(order);
            db.PlatformOrders.Add(order);
            await db.SaveChangesAsync();
            return order;
        }

        // ---- Sorting / search ----------------------------------------------------------------

        [Fact]
        public async Task Default_And_Name_Sorts_Put_BestSellers_First_By_Sales_Even_When_Alphabetically_Later()
        {
            await using var db = CreateContext();
            var plain = Product("Aardvark Mug");
            var bestLow = Product("Zebra Bag", bestSeller: true);
            var bestHigh = Product("Yak Wool", bestSeller: true);
            db.MarketplaceItems.AddRange(plain, bestLow, bestHigh);
            await db.SaveChangesAsync();

            AddPaidSale(db, plain, 50);
            AddPaidSale(db, bestLow, 1);
            AddPaidSale(db, bestHigh, 7);
            await db.SaveChangesAsync();

            var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build();
            var svc = new MarketplaceService(db, new NoopRoleService(), new NoopStockAlertService(), CreateSearchEngine(db), config);

            var relevant = await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "MostRelevant" });
            Assert.Equal(new[] { "Yak Wool", "Zebra Bag", "Aardvark Mug" }, relevant.Items.Select(i => i.Name));

            var byName = await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "name" });
            Assert.Equal(new[] { "Yak Wool", "Zebra Bag", "Aardvark Mug" }, byName.Items.Select(i => i.Name));

            var best = await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "BestSellers" });
            Assert.Equal(new[] { "Yak Wool", "Zebra Bag", "Aardvark Mug" }, best.Items.Select(i => i.Name));
            Assert.Equal(7, best.Items[0].SoldQuantity);
        }

        [Fact]
        public async Task Explicit_Newest_Oldest_And_Price_Sorts_Apply_Strictly()
        {
            await using var db = CreateContext();
            var now = DateTime.UtcNow;
            var cheapOld = Product("Cheap Old", created: now.AddDays(-10));
            cheapOld.Price = 10m;
            var priceyNew = Product("Pricey New", bestSeller: true, created: now);
            priceyNew.Price = 500m;
            db.MarketplaceItems.AddRange(cheapOld, priceyNew);
            await db.SaveChangesAsync();

            var svc = new MarketplaceService(db, new NoopRoleService(), new NoopStockAlertService(), CreateSearchEngine(db), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());

            Assert.Equal("Pricey New", (await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "Newest" })).Items[0].Name);
            Assert.Equal("Cheap Old", (await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "Oldest" })).Items[0].Name);
            Assert.Equal("Cheap Old", (await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "PriceLowHigh" })).Items[0].Name);
            Assert.Equal("Pricey New", (await svc.BrowseAsync(new MarketplaceBrowseQuery { Sort = "PriceHighLow" })).Items[0].Name);
        }

        [Fact]
        public async Task Search_Matches_Keywords_And_Category_And_Filters_By_Category()
        {
            await using var db = CreateContext();
            var gadgets = new MarketplaceProductCategory { Name = "Gadgets", IsActive = true };
            var food = new MarketplaceProductCategory { Name = "Snacks", IsActive = true };
            db.MarketplaceProductCategories.AddRange(gadgets, food);
            await db.SaveChangesAsync();

            var phone = Product("Handset X");
            phone.CategoryId = gadgets.Id;
            phone.SearchKeywords = "smartphone mobile";
            var chips = Product("Crunchy Chips");
            chips.CategoryId = food.Id;
            db.MarketplaceItems.AddRange(phone, chips);
            await db.SaveChangesAsync();

            var svc = new MarketplaceService(db, new NoopRoleService(), new NoopStockAlertService(), CreateSearchEngine(db), new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build());

            var byKeyword = await svc.BrowseAsync(new MarketplaceBrowseQuery { Search = "smartphone" });
            Assert.Single(byKeyword.Items);
            Assert.Equal("Handset X", byKeyword.Items[0].Name);
            Assert.Equal("Gadgets", byKeyword.Items[0].CategoryName);

            var byCategoryName = await svc.BrowseAsync(new MarketplaceBrowseQuery { Search = "snacks" });
            Assert.Equal("Crunchy Chips", Assert.Single(byCategoryName.Items).Name);

            var byFilter = await svc.BrowseAsync(new MarketplaceBrowseQuery { CategoryId = food.Id });
            Assert.Equal("Crunchy Chips", Assert.Single(byFilter.Items).Name);

            var categories = await svc.GetCategoriesAsync();
            Assert.Equal(2, categories.Count);
        }

        [Fact]
        public void Units_Are_Validated_Against_The_Standard_List()
        {
            Assert.Equal("Piece", ProductUnits.NormalizeOrThrow("piece"));
            Assert.Equal("kg", ProductUnits.NormalizeOrThrow(" KG "));
            Assert.Equal("Piece", ProductUnits.NormalizeOrThrow("pcs"));
            Assert.Null(ProductUnits.NormalizeOrThrow("  "));
            Assert.Throws<InvalidOperationException>(() => ProductUnits.NormalizeOrThrow("furlong"));
            Assert.Equal(20, ProductUnits.All.Count);
        }

        private static void AddPaidSale(AppDbContext db, MarketplaceItem product, int qty)
        {
            db.PlatformOrders.Add(new PlatformOrder
            {
                OrderNumber = "ORD-" + Guid.NewGuid().ToString("N")[..10],
                BuyerUserId = "buyer-1",
                ProviderUserId = product.VendorId,
                ProviderRole = "Vendor",
                ListingId = product.Id,
                ListingTitle = product.Name,
                Status = OrderStatuses.Paid,
                PaymentStatus = "Paid",
                LineItems = { new OrderLineItem { ProductId = product.Id, ProductName = product.Name, Quantity = qty } }
            });
        }

        // ---- Reservation lifecycle -----------------------------------------------------------

        [Fact]
        public async Task Expired_Reservation_Is_Released_Once_And_Order_Marked_Expired()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 10);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var notifications = new RecordingNotifications();
            var reservations = CreateReservations(db, notifications);
            var order = await ReservedOrderAsync(db, reservations, product, 3);
            order.ReservationExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();

            Assert.Equal(1, await reservations.ExpireDueReservationsAsync(CancellationToken.None));
            Assert.Equal(0, await reservations.ExpireDueReservationsAsync(CancellationToken.None));

            var reloaded = await db.PlatformOrders.AsNoTracking().FirstAsync(o => o.OrderId == order.OrderId);
            Assert.Equal(OrderStatuses.Expired, reloaded.Status);
            Assert.Equal(OrderReservationStates.Released, reloaded.ReservationState);
            Assert.Equal(0, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).ReservedQuantity);

            var releases = await db.InventoryTransactions
                .Where(t => t.TransactionType == InventoryMovementTypes.Release && t.Reason == "ReservationExpired")
                .ToListAsync();
            Assert.Single(releases);
            Assert.Contains("Order reservation expired", notifications.Titles);
        }

        [Fact]
        public async Task Orders_With_Uploaded_Proof_Do_Not_Expire()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 10);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 2);
            order.ReservationExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            order.PaymentStatus = "PendingVerification";
            await db.SaveChangesAsync();

            Assert.Equal(0, await reservations.ExpireDueReservationsAsync(CancellationToken.None));
            Assert.Equal(2, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).ReservedQuantity);
        }

        [Fact]
        public async Task Commit_Deducts_Stock_Once_And_Is_Idempotent()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 10);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 4);

            await reservations.CommitAsync(order, "admin-1");
            await db.SaveChangesAsync();
            await reservations.CommitAsync(order, "admin-1");
            await db.SaveChangesAsync();

            var stored = await db.MarketplaceItems.AsNoTracking().FirstAsync();
            Assert.Equal(6, stored.CurrentQuantity);
            Assert.Equal(0, stored.ReservedQuantity);
            Assert.Single(await db.InventoryTransactions.Where(t => t.TransactionType == InventoryMovementTypes.Sale).ToListAsync());
            Assert.Equal(OrderReservationStates.Committed, order.ReservationState);
        }

        [Fact]
        public async Task Release_Is_Idempotent()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 10);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 5);

            await reservations.ReleaseAsync(order, "vendor-a", "PaymentRejected", "rejected");
            await db.SaveChangesAsync();
            await reservations.ReleaseAsync(order, "vendor-a", "PaymentRejected", "rejected");
            await db.SaveChangesAsync();

            Assert.Equal(0, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).ReservedQuantity);
            Assert.Single(await db.InventoryTransactions.Where(t => t.TransactionType == InventoryMovementTypes.Release).ToListAsync());
        }

        [Fact]
        public async Task Approving_A_Released_Order_Revalidates_Stock()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 3);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 3);
            order.ReservationExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
            await reservations.ExpireDueReservationsAsync(CancellationToken.None);

            // Another buyer now holds the remaining stock.
            var stored = await db.MarketplaceItems.FirstAsync();
            stored.ReservedQuantity = 2;
            await db.SaveChangesAsync();

            var expired = await db.PlatformOrders.Include(o => o.LineItems).FirstAsync(o => o.OrderId == order.OrderId);
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => reservations.CommitAsync(expired, "admin-1"));
            Assert.Contains("only 1", ex.Message);
            Assert.Equal(3, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).CurrentQuantity);

            // Stock frees up again: approval now succeeds and deducts exactly once.
            stored = await db.MarketplaceItems.FirstAsync();
            stored.ReservedQuantity = 0;
            await db.SaveChangesAsync();
            await reservations.CommitAsync(expired, "admin-1");
            await db.SaveChangesAsync();

            var final = await db.MarketplaceItems.AsNoTracking().FirstAsync();
            Assert.Equal(0, final.CurrentQuantity);
            Assert.Equal(0, final.ReservedQuantity);
        }

        [Fact]
        public async Task Cod_Orders_Do_Not_Expire_Reservations()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 10);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 2);
            order.PaymentMethod = PaymentMethods.Cod;
            order.PaymentStatus = "CashOnDelivery";
            order.ReservationExpiresAt = DateTime.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();

            Assert.Equal(0, await reservations.ExpireDueReservationsAsync(CancellationToken.None));
            Assert.Equal(2, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).ReservedQuantity);
        }

        [Fact]
        public async Task RestoreCommitted_Returns_Stock_Once()
        {
            await using var db = CreateContext();
            var product = Product("Lamp", stock: 20);
            db.MarketplaceItems.Add(product);
            await db.SaveChangesAsync();

            var reservations = CreateReservations(db);
            var order = await ReservedOrderAsync(db, reservations, product, 5);
            await reservations.CommitAsync(order, "admin-1");
            await db.SaveChangesAsync();

            Assert.Equal(15, (await db.MarketplaceItems.AsNoTracking().FirstAsync()).CurrentQuantity);

            await reservations.RestoreCommittedAsync(order, "buyer-1", "OrderCancel", "cancelled");
            await db.SaveChangesAsync();
            await reservations.RestoreCommittedAsync(order, "buyer-1", "OrderCancel", "cancelled");
            await db.SaveChangesAsync();

            var stored = await db.MarketplaceItems.AsNoTracking().FirstAsync();
            Assert.Equal(20, stored.CurrentQuantity);
            Assert.Equal(OrderReservationStates.Released, order.ReservationState);
            Assert.Single(await db.InventoryTransactions.Where(t => t.TransactionType == InventoryMovementTypes.Return).ToListAsync());
        }
    }
}
