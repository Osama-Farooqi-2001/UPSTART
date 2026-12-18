using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;
using Upstart.Services.Platform.Yuta;
using Xunit;

namespace Upstart.Tests
{
    public class YutaAiServiceTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            return new AppDbContext(options);
        }

        private static ApplicationUser MakeUser(string id, string first, string last, bool active = true, bool verified = true) =>
            new()
            {
                Id = id,
                UserName = first.ToLowerInvariant(),
                Email = $"{first.ToLowerInvariant()}@example.com",
                FirstName = first,
                LastName = last,
                CNIC = "12345-1234567-1",
                DateOfBirth = new DateTime(1990, 1, 1),
                IsActive = active,
                IsVerified = verified,
                CreatedDate = DateTime.UtcNow
            };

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
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
        }

        private sealed class StubRoleService : IRoleService
        {
            private readonly Dictionary<string, string> _roles;
            private readonly HashSet<string> _superAdmins;

            public StubRoleService(Dictionary<string, string> roles, params string[] superAdmins)
            {
                _roles = roles;
                _superAdmins = new HashSet<string>(superAdmins);
            }

            public Task<string> GetUserRoleAsync(string userId) =>
                Task.FromResult(_roles.TryGetValue(userId, out var role) ? role : string.Empty);

            public Task<bool> IsSuperAdminAsync(string userId) =>
                Task.FromResult(_superAdmins.Contains(userId));

            public bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId) => false;
            public string GetDashboardRoute(string role) => "/";
        }

        private sealed class NullOpenRouter : IYutaOpenRouterClient
        {
            public bool IsConfigured => false;
            public Task<string?> CompleteAsync(string systemPrompt, string userMessage, CancellationToken ct = default) =>
                Task.FromResult<string?>(null);
        }

        private sealed class FixedOpenRouter : IYutaOpenRouterClient
        {
            private readonly string? _reply;
            public bool IsConfigured => true;
            public string? LastUserMessage { get; private set; }

            public FixedOpenRouter(string? reply) => _reply = reply;

            public Task<string?> CompleteAsync(string systemPrompt, string userMessage, CancellationToken ct = default)
            {
                LastUserMessage = userMessage;
                return Task.FromResult(_reply);
            }
        }

        private static YutaAiService CreateService(AppDbContext db, IRoleService roles, IYutaOpenRouterClient? openRouter = null)
        {
            return new YutaAiService(
                new YutaIntentGate(),
                new YutaDbQueryService(db),
                openRouter ?? new NullOpenRouter(),
                new YutaRateLimiter(new MemoryCache(new MemoryCacheOptions())),
                roles,
                NullLogger<YutaAiService>.Instance);
        }

        private static async Task SeedBaseUsers(AppDbContext db)
        {
            db.Users.Add(MakeUser("e1", "Ali", "Entrepreneur"));
            db.Users.Add(MakeUser("m1", "Sara", "Mentor"));
            db.Users.Add(MakeUser("v1", "Omar", "Vendor"));
            db.Users.Add(MakeUser("mk1", "Noor", "Marketing"));
            db.Users.Add(MakeUser("k1", "Zain", "Courier"));
            SeedRole(db, "e1", AppRoles.Entrepreneur);
            SeedRole(db, "m1", AppRoles.Mentor);
            SeedRole(db, "v1", AppRoles.Vendor);
            SeedRole(db, "mk1", AppRoles.Marketing);
            SeedRole(db, "k1", AppRoles.Courier);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "m1",
                Category = "saffron farming",
                Domain = "agriculture",
                Bio = "I mentor saffron exporters",
                VerificationStatus = "Verified",
                IsProfileComplete = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "v1",
                Category = "saffron supplies",
                Domain = "agriculture",
                Bio = "Supplier of saffron bulbs",
                VerificationStatus = "Verified",
                IsProfileComplete = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "mk1",
                Category = "digital marketing",
                Domain = "retail",
                Bio = "Social campaigns",
                VerificationStatus = "Verified",
                IsProfileComplete = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        [Theory]
        [InlineData("what is his CNIC")]
        [InlineData("tell me the password")]
        public async Task Secrets_Are_Blocked(string question)
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = question });

            Assert.True(res.Blocked);
            Assert.False(res.UsedLlm);
        }

        [Fact]
        public async Task Out_Of_Scope_Is_Refused()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = "who won the cricket match yesterday" });

            Assert.Contains("outside Upstart", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.False(res.UsedLlm);
        }

        [Fact]
        public async Task Pending_And_Active_Orders_Come_From_Database()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.PlatformOrders.Add(new PlatformOrder
            {
                OrderNumber = "O1",
                BuyerUserId = "e1",
                ProviderUserId = "v1",
                ProviderRole = AppRoles.Vendor,
                ListingTitle = "Box",
                PriceSnapshot = 100,
                Quantity = 1,
                TotalAmount = 100,
                Status = "Pending",
                PaymentStatus = "PendingVerification",
                FulfillmentStatus = "Processing",
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                IsCancelled = false
            });
            db.PlatformOrders.Add(new PlatformOrder
            {
                OrderNumber = "O2",
                BuyerUserId = "e1",
                ProviderUserId = "v1",
                ProviderRole = AppRoles.Vendor,
                ListingTitle = "Jar",
                PriceSnapshot = 50,
                Quantity = 1,
                TotalAmount = 50,
                Status = "Completed",
                PaymentStatus = "Paid",
                FulfillmentStatus = "Delivered",
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                IsCancelled = false
            });
            await db.SaveChangesAsync();
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var pending = await svc.ChatAsync("e1", new YutaChatRequest { Message = "how many of my orders are pending" });
            var active = await svc.ChatAsync("e1", new YutaChatRequest { Message = "do I have any active orders" });
            var undelivered = await svc.ChatAsync("e1", new YutaChatRequest { Message = "are there orders yet to be delivered" });
            var pendingPay = await svc.ChatAsync("e1", new YutaChatRequest { Message = "any pending payments" });
            var cancelledAsk = await svc.ChatAsync("e1", new YutaChatRequest { Message = "any orders that were cancled?" });

            Assert.Contains("1 pending payment(s)/verification", pending.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Orders yet to be delivered: 1", active.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(nameof(YutaIntent.MyOrders), pending.Intent);
            Assert.Equal(nameof(YutaIntent.MyOrders), undelivered.Intent);
            Assert.Equal(nameof(YutaIntent.MyOrders), pendingPay.Intent);
            Assert.Equal(nameof(YutaIntent.MyOrders), cancelledAsk.Intent);
            Assert.Contains("Orders yet to be delivered: 1", undelivered.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("1 pending payment(s)/verification", pendingPay.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("cancelled order", cancelledAsk.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Active_Sessions_Come_From_Bookings()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.MentorBookings.Add(new MentorBooking
            {
                EntrepreneurUserId = "e1",
                MentorUserId = "m1",
                ScheduledAt = DateTime.UtcNow.AddDays(1),
                Status = "Confirmed",
                CreatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = "do I have any active sessions" });

            Assert.Contains("1 active/upcoming", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Sara", res.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Recommend_Mentors_For_Niche_Hits_Database()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "I wanna start a saffron business please recommend me mentors for it"
            });

            Assert.Contains("mentor", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(res.Sources!.Select(s => s.RecordId), id => id == "m1");
            Assert.Contains(res.Matches!, m => MatchUserId(m) == "m1");
        }

        [Fact]
        public async Task Recommend_Suppliers_For_Niche_Hits_Vendors()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "I wanna start a saffron business please recommend me suppliers for it"
            });

            Assert.Contains("vendor", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(res.Matches!, m => MatchUserId(m) == "v1");
        }

        [Fact]
        public async Task Marketing_Within_Budget_Prefers_Under_Then_Closest_Over()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.Users.Add(MakeUser("mk2", "Expensive", "Agency"));
            SeedRole(db, "mk2", AppRoles.Marketing);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "mk2",
                Category = "marketing",
                Domain = "retail",
                Bio = "Premium campaigns",
                VerificationStatus = "Verified",
                IsProfileComplete = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.ServiceOfferings.Add(new ServiceOffering
            {
                UserId = "mk1",
                Role = AppRoles.Marketing,
                Title = "Starter social pack",
                Description = "Budget marketing",
                Category = "marketing",
                Domain = "retail",
                BasePrice = 3000,
                PriceUnit = "project",
                IsActive = true,
                SavedAsDraft = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.ServiceOfferings.Add(new ServiceOffering
            {
                UserId = "mk2",
                Role = AppRoles.Marketing,
                Title = "Enterprise pack",
                Description = "Premium marketing",
                Category = "marketing",
                Domain = "retail",
                BasePrice = 9000,
                PriceUnit = "project",
                IsActive = true,
                SavedAsDraft = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "get me marketing service provided within 5000 budget per order"
            });

            Assert.Contains("5000", res.Reply);
            Assert.Equal("mk1", MatchUserId(res.Matches![0]));
            // Closest over-budget may backfill after under-budget hits.
            Assert.Contains(res.Matches!, m => MatchUserId(m) == "mk1");
        }

        [Fact]
        public async Task Screenshot_Fluff_Falls_Back_To_Database_Reply()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.PlatformOrders.Add(new PlatformOrder
            {
                OrderNumber = "O9",
                BuyerUserId = "e1",
                ProviderUserId = "v1",
                ProviderRole = AppRoles.Vendor,
                ListingTitle = "Item",
                PriceSnapshot = 10,
                Quantity = 1,
                TotalAmount = 10,
                Status = "Pending",
                PaymentStatus = "Pending",
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                IsCancelled = false
            });
            await db.SaveChangesAsync();

            var fluff = new FixedOpenRouter(
                "Ask about pending verifications, users, or marketplace — I can pull live data.");
            var svc = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }),
                fluff);

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = "how many of my orders are pending" });

            Assert.DoesNotContain("pull live data", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("1 pending payment(s)/verification", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.True(res.Degraded);
            Assert.False(res.UsedLlm);
        }

        [Fact]
        public async Task Grounded_Llm_Reply_Is_Kept()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.PlatformOrders.Add(new PlatformOrder
            {
                OrderNumber = "O3",
                BuyerUserId = "e1",
                ProviderUserId = "v1",
                ProviderRole = AppRoles.Vendor,
                ListingTitle = "Item",
                PriceSnapshot = 10,
                Quantity = 1,
                TotalAmount = 10,
                Status = "Pending",
                PaymentStatus = "Pending",
                CreatedDate = DateTime.UtcNow,
                UpdatedDate = DateTime.UtcNow,
                IsCancelled = false
            });
            await db.SaveChangesAsync();

            var llm = new FixedOpenRouter("You currently have 1 order pending payment or verification.");
            var svc = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }),
                llm);

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = "how many of my orders are pending" });

            Assert.Equal("You currently have 1 order pending payment or verification.", res.Reply);
            Assert.True(res.UsedLlm);
            Assert.False(res.Degraded);
            Assert.Contains("1 pending payment(s)/verification", llm.LastUserMessage, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Intent_Gate_Extracts_Budget_And_Niche()
        {
            var gate = new YutaIntentGate();
            var d = gate.Classify("get me marketing service within 5k PKR for retail");
            Assert.Equal(YutaIntent.RecommendMarketing, d.Intent);
            Assert.Equal(5000m, d.Budget);

            var mentors = gate.Classify("I wanna start a saffron business please recommend me mentors for it");
            Assert.Equal(YutaIntent.RecommendMentors, mentors.Intent);
            Assert.Contains("saffron", mentors.Niche ?? "", StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("how are you")]
        [InlineData("How are you?")]
        [InlineData("how's it going")]
        [InlineData("hi")]
        [InlineData("hi how are you")]
        [InlineData("hello, how are you?")]
        [InlineData("hey yuta")]
        [InlineData("how r u")]
        public void Intent_Gate_Treats_Small_Talk_As_Greeting(string message)
        {
            var gate = new YutaIntentGate();
            Assert.Equal(YutaIntent.Greeting, gate.Classify(message).Intent);
        }

        [Theory]
        [InlineData("how meny menters r thr", YutaIntent.CountRole, AppRoles.Mentor)]
        [InlineData("plz recomend menters for perfume", YutaIntent.RecommendMentors, AppRoles.Mentor)]
        [InlineData("is der any venders for saffron", YutaIntent.CountRole, AppRoles.Vendor)]
        [InlineData("wanna get markiting within 5k pkr", YutaIntent.RecommendMarketing, AppRoles.Marketing)]
        [InlineData("how meny produts on marketplace", YutaIntent.MarketplaceProducts, null)]
        public void Intent_Gate_Understands_Improper_English(string message, YutaIntent intent, string? role)
        {
            var gate = new YutaIntentGate();
            var d = gate.Classify(message);
            Assert.Equal(intent, d.Intent);
            if (role != null)
            {
                Assert.Equal(role, d.TargetRole);
            }

            Assert.NotEqual(YutaIntent.OutOfScope, d.Intent);
        }

        [Fact]
        public void Intent_Gate_Soft_Ask_Instead_Of_Hard_Refuse_For_Platform_Gibberish()
        {
            var gate = new YutaIntentGate();
            var d = gate.Classify("need help wit mentor stuff on upstart plz");
            Assert.NotEqual(YutaIntent.OutOfScope, d.Intent);
            Assert.True(
                d.Intent is YutaIntent.RecommendMentors or YutaIntent.SoftPlatformAsk or YutaIntent.CountRole,
                $"Expected mentor/soft ask, got {d.Intent}");
        }

        [Theory]
        [InlineData("how many mentors are there on the platform right now?", YutaIntent.CountRole, AppRoles.Mentor)]
        [InlineData("how many vendors are there?", YutaIntent.CountRole, AppRoles.Vendor)]
        [InlineData("are there any users pending verification?", YutaIntent.AdminPendingVerification, null)]
        [InlineData("are there users awaiting approval for verification?", YutaIntent.AdminPendingVerification, null)]
        [InlineData("are there any users awaiting approval for verification?", YutaIntent.AdminPendingVerification, null)]
        [InlineData("users awaiting approval for verification", YutaIntent.AdminPendingVerification, null)]
        [InlineData("are there any users that are not verified", YutaIntent.AdminPendingVerification, null)]
        [InlineData("unverified users?", YutaIntent.AdminPendingVerification, null)]
        [InlineData("what about mentors?", YutaIntent.RecommendMentors, AppRoles.Mentor)]
        public void Intent_Gate_Counts_Admin_And_Followups(string message, YutaIntent intent, string? role)
        {
            var gate = new YutaIntentGate();
            var d = gate.Classify(message);
            Assert.Equal(intent, d.Intent);
            if (role != null)
            {
                Assert.Equal(role, d.TargetRole);
            }

            Assert.True(string.IsNullOrWhiteSpace(d.Niche), $"Niche should be empty for '{message}', got '{d.Niche}'");
        }

        [Theory]
        [InlineData("how many product do i have", YutaIntent.MyProducts)]
        [InlineData("how many products do I have?", YutaIntent.MyProducts)]
        [InlineData("my products", YutaIntent.MyProducts)]
        [InlineData("how many products on the marketplace", YutaIntent.MarketplaceProducts)]
        [InlineData("low stock", YutaIntent.LowStock)]
        [InlineData("what's in my cart", YutaIntent.MyCart)]
        [InlineData("my connections", YutaIntent.MyNetwork)]
        [InlineData("my inquiries", YutaIntent.MyInquiries)]
        [InlineData("find products for perfume", YutaIntent.RecommendProducts)]
        [InlineData("compare services", YutaIntent.Navigation)]
        public void Intent_Gate_Product_And_Commerce_Questions(string message, YutaIntent intent)
        {
            var gate = new YutaIntentGate();
            Assert.Equal(intent, gate.Classify(message).Intent);
        }

        [Fact]
        public async Task Vendor_Product_Count_From_Database()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.MarketplaceItems.Add(new MarketplaceItem
            {
                VendorId = "v1",
                Name = "Glass Jar",
                Price = 200,
                CurrentQuantity = 10,
                InitialQuantity = 10,
                Status = ProductStatuses.Published,
                ApprovalStatus = ProductStatuses.Approved,
                IsActive = true,
                ManageStock = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.MarketplaceItems.Add(new MarketplaceItem
            {
                VendorId = "v1",
                Name = "Draft Box",
                Price = 50,
                CurrentQuantity = 0,
                InitialQuantity = 0,
                Status = ProductStatuses.Draft,
                ApprovalStatus = ProductStatuses.Draft,
                IsActive = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var svc = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["v1"] = AppRoles.Vendor }));

            var res = await svc.ChatAsync("v1", new YutaChatRequest { Message = "how many products do I have?" });
            Assert.Contains("2", res.Reply);
            Assert.Contains("Published/active 1", res.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Count_Role_And_Pending_Verification_From_Database()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.Users.Add(MakeUser("a1", "Admin", "One"));
            SeedRole(db, "a1", AppRoles.Admin);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "e1",
                VerificationStatus = VerificationStatus.Submitted,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var admin = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["a1"] = AppRoles.Admin }));

            var mentors = await admin.ChatAsync("a1", new YutaChatRequest
            {
                Message = "how many mentors are there on the platform right now?"
            });
            Assert.Contains("1", mentors.Reply);
            Assert.Contains("Mentor", mentors.Reply, StringComparison.OrdinalIgnoreCase);

            var pending = await admin.ChatAsync("a1", new YutaChatRequest
            {
                Message = "are there any users pending verification?"
            });
            Assert.Contains("submitted", pending.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("1", pending.Reply);

            var bare = await admin.ChatAsync("a1", new YutaChatRequest { Message = "what about mentors?" });
            Assert.Contains("mentor", bare.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(bare.Matches!, m => MatchUserId(m) == "m1");
        }

        [Fact]
        public async Task Pending_Verification_Is_Admin_Only()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.Users.Add(MakeUser("a1", "Admin", "One"));
            db.Users.Add(MakeUser("sa1", "Super", "Admin"));
            SeedRole(db, "a1", AppRoles.Admin);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "e1",
                VerificationStatus = VerificationStatus.Submitted,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));
            var vendor = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["v1"] = AppRoles.Vendor }));
            var admin = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["a1"] = AppRoles.Admin }));
            var superAdmin = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["sa1"] = AppRoles.Entrepreneur }, "sa1"));

            const string question = "are there users awaiting approval for verification?";

            var deniedEntrepreneur = await entrepreneur.ChatAsync("e1", new YutaChatRequest { Message = question });
            Assert.True(deniedEntrepreneur.Blocked);
            Assert.Contains("Admin only", deniedEntrepreneur.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("submitted", deniedEntrepreneur.Reply, StringComparison.OrdinalIgnoreCase);

            var deniedVendor = await vendor.ChatAsync("v1", new YutaChatRequest { Message = question });
            Assert.True(deniedVendor.Blocked);
            Assert.Contains("Admin only", deniedVendor.Reply, StringComparison.OrdinalIgnoreCase);

            var allowedAdmin = await admin.ChatAsync("a1", new YutaChatRequest { Message = question });
            Assert.False(allowedAdmin.Blocked);
            Assert.Contains("submitted", allowedAdmin.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("1", allowedAdmin.Reply);

            var allowedSuper = await superAdmin.ChatAsync("sa1", new YutaChatRequest { Message = question });
            Assert.False(allowedSuper.Blocked);
            Assert.Contains("submitted", allowedSuper.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("what can you do?")]
        [InlineData("what can you do")]
        [InlineData("what can you help me with")]
        public void What_Can_You_Do_Is_Capabilities(string message)
        {
            var gate = new YutaIntentGate();
            Assert.Equal(YutaIntent.Capabilities, gate.Classify(message).Intent);
        }

        [Fact]
        public async Task Capabilities_Are_Short_And_Admin_Gets_Verification()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.Users.Add(MakeUser("a1", "Admin", "One"));
            SeedRole(db, "a1", AppRoles.Admin);
            await db.SaveChangesAsync();

            var admin = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["a1"] = AppRoles.Admin }));
            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var adminReply = await admin.ChatAsync("a1", new YutaChatRequest { Message = "what can you do?" });
            Assert.False(adminReply.Blocked);
            Assert.Equal(YutaPolicy.AdminCapabilities, adminReply.Reply);
            Assert.Contains("pending verification", adminReply.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", adminReply.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.True(adminReply.Reply.Length <= YutaPolicy.MaxReplyChars);

            var userReply = await entrepreneur.ChatAsync("e1", new YutaChatRequest { Message = "what can you do?" });
            Assert.Equal(YutaPolicy.Capabilities, userReply.Reply);
            Assert.DoesNotContain("pending verification", userReply.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("who are they")]
        [InlineData("who?")]
        [InlineData("which ones")]
        [InlineData("list them")]
        [InlineData("show them")]
        public void Provider_FollowUps_Name_The_Latest_Role(string message)
        {
            var gate = new YutaIntentGate();
            var history = MarketingCountHistory();
            var followUp = gate.Classify(message, history);
            Assert.Equal(YutaIntent.RecommendMarketing, followUp.Intent);
            Assert.True(followUp.ListNames);
            Assert.False(followUp.ListPrices);
            Assert.False(followUp.ListDetails);
        }

        [Fact]
        public void Price_And_Detail_FollowUps_Stay_On_The_Latest_Role()
        {
            var gate = new YutaIntentGate();
            var history = MarketingCountHistory();

            var prices = gate.Classify("how much do they charge?", history);
            Assert.Equal(YutaIntent.RecommendMarketing, prices.Intent);
            Assert.True(prices.ListPrices);

            var details = gate.Classify("what do they offer", history);
            Assert.Equal(YutaIntent.RecommendMarketing, details.Intent);
            Assert.True(details.ListDetails);

            Assert.Equal(YutaIntent.OutOfScope, gate.Classify("who?").Intent);
            Assert.Equal(YutaPolicy.NameWhichRole, gate.Classify("name them", new List<YutaChatTurn>
            {
                new() { Role = "user", Content = "hi" },
                new() { Role = "assistant", Content = "Hi. How can I help?" }
            }).RefuseMessage);
        }

        [Fact]
        public async Task Entrepreneur_Who_Are_They_Names_Marketing()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var named = await entrepreneur.ChatAsync("e1", new YutaChatRequest
            {
                Message = "who are they",
                History = MarketingCountHistory()
            });

            Assert.False(named.Blocked);
            Assert.Contains("Noor Marketing", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", named.Reply, StringComparison.OrdinalIgnoreCase);
        }

        private static List<YutaChatTurn> MarketingCountHistory() => new()
        {
            new() { Role = "user", Content = "are there no mentors?" },
            new() { Role = "assistant", Content = "There are 2 active mentors on the platform." },
            new() { Role = "user", Content = "are there marketing service avalible on upstart?" },
            new() { Role = "assistant", Content = "Active Marketings on the platform: 3. Total Marketing role rows: 3." }
        };

        [Theory]
        [InlineData("how many marketing services are there?", AppRoles.Marketing)]
        [InlineData("are there marketing services avalible?", AppRoles.Marketing)]
        [InlineData("is marketing available on upstart?", AppRoles.Marketing)]
        [InlineData("how many corurior are there?", AppRoles.Courier)]
        [InlineData("are there any corurior on upstart?", AppRoles.Courier)]
        [InlineData("is there a corurior avalible?", AppRoles.Courier)]
        [InlineData("are there no mentors?", AppRoles.Mentor)]
        [InlineData("are there any courior on upstart?", AppRoles.Courier)]
        [InlineData("are there couriers?", AppRoles.Courier)]
        public void Mentor_And_Courier_Questions_Count_That_Role(string message, string role)
        {
            var gate = new YutaIntentGate();
            var decision = gate.Classify(message);
            Assert.Equal(YutaIntent.CountRole, decision.Intent);
            Assert.Equal(role, decision.TargetRole);
        }

        [Theory]
        [InlineData("name them", AppRoles.Mentor, YutaIntent.RecommendMentors)]
        [InlineData("who are they", AppRoles.Mentor, YutaIntent.RecommendMentors)]
        [InlineData("how much do they charge?", AppRoles.Mentor, YutaIntent.RecommendMentors)]
        [InlineData("what do they offer", AppRoles.Mentor, YutaIntent.RecommendMentors)]
        [InlineData("name them", AppRoles.Courier, YutaIntent.RecommendCouriers)]
        [InlineData("who?", AppRoles.Courier, YutaIntent.RecommendCouriers)]
        [InlineData("their prices", AppRoles.Courier, YutaIntent.RecommendCouriers)]
        [InlineData("tell me more", AppRoles.Courier, YutaIntent.RecommendCouriers)]
        [InlineData("name them", AppRoles.Marketing, YutaIntent.RecommendMarketing)]
        [InlineData("who are they", AppRoles.Marketing, YutaIntent.RecommendMarketing)]
        [InlineData("how much do they charge?", AppRoles.Marketing, YutaIntent.RecommendMarketing)]
        [InlineData("what do they offer", AppRoles.Marketing, YutaIntent.RecommendMarketing)]
        public void Mentor_And_Courier_FollowUps_Stay_On_That_Role(string message, string role, YutaIntent intent)
        {
            var gate = new YutaIntentGate();
            var history = role switch
            {
                AppRoles.Mentor => new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there no mentors?" },
                    new() { Role = "assistant", Content = "There are 2 active mentors on the platform." }
                },
                AppRoles.Marketing => new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there marketing services avalible on upstart?" },
                    new() { Role = "assistant", Content = "Active Marketings on the platform: 3. Total Marketing role rows: 3." }
                },
                _ => new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there any corurior on upstart?" },
                    new() { Role = "assistant", Content = "Active Couriers on the platform: 1. Total Courier role rows: 1." }
                }
            };

            var followUp = gate.Classify(message, history);
            Assert.Equal(intent, followUp.Intent);
            Assert.True(followUp.ListNames);
            if (message.Contains("charge", StringComparison.OrdinalIgnoreCase) || message.Contains("prices", StringComparison.OrdinalIgnoreCase))
            {
                Assert.True(followUp.ListPrices);
            }

            if (message.Contains("offer", StringComparison.OrdinalIgnoreCase) || message.Contains("more", StringComparison.OrdinalIgnoreCase))
            {
                Assert.True(followUp.ListDetails);
            }
        }

        [Fact]
        public async Task Entrepreneur_Can_Name_Mentors_And_Couriers()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var mentors = await entrepreneur.ChatAsync("e1", new YutaChatRequest
            {
                Message = "name them",
                History = new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there no mentors?" },
                    new() { Role = "assistant", Content = "There are 2 active mentors on the platform." }
                }
            });
            Assert.False(mentors.Blocked);
            Assert.Contains("Sara Mentor", mentors.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", mentors.Reply, StringComparison.OrdinalIgnoreCase);

            var couriers = await entrepreneur.ChatAsync("e1", new YutaChatRequest
            {
                Message = "who are they",
                History = new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there any courior on upstart?" },
                    new() { Role = "assistant", Content = "Active Couriers on the platform: 1." }
                }
            });
            Assert.False(couriers.Blocked);
            Assert.Contains("Zain Courier", couriers.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", couriers.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Name_Them_After_Marketing_Names_That_Role()
        {
            var gate = new YutaIntentGate();
            var history = new List<YutaChatTurn>
            {
                new() { Role = "user", Content = "are there no mentors?" },
                new() { Role = "assistant", Content = "There are 2 active mentors on the platform." },
                new() { Role = "user", Content = "are there marketing service avalible on upstart?" },
                new() { Role = "assistant", Content = "Active Marketings on the platform: 3. Total Marketing role rows: 3." }
            };

            var followUp = gate.Classify("name them", history);
            Assert.Equal(YutaIntent.RecommendMarketing, followUp.Intent);
            Assert.True(followUp.ListNames);
            Assert.True(string.IsNullOrWhiteSpace(followUp.Niche));
        }

        [Fact]
        public async Task Entrepreneur_Can_Name_Marketing_After_A_Count()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var named = await entrepreneur.ChatAsync("e1", new YutaChatRequest
            {
                Message = "name them",
                History = new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there marketing service avalible on upstart?" },
                    new() { Role = "assistant", Content = "Active Marketings on the platform: 3. Total Marketing role rows: 3." }
                }
            });

            Assert.False(named.Blocked);
            Assert.Contains("Noor Marketing", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("noor@example.com", named.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Name_Them_After_Verification_Is_Admin_Name_List()
        {
            var gate = new YutaIntentGate();
            var history = new List<YutaChatTurn>
            {
                new() { Role = "user", Content = "are there any users pending verification?" },
                new()
                {
                    Role = "assistant",
                    Content = "There are 0 users awaiting admin review. There are 6 users that have not submitted yet."
                }
            };

            var followUp = gate.Classify("name them", history);
            Assert.Equal(YutaIntent.AdminPendingVerification, followUp.Intent);
            Assert.True(followUp.ListNames);

            var bare = gate.Classify("name them");
            Assert.Equal(YutaIntent.OutOfScope, bare.Intent);
            Assert.False(bare.ListNames);
        }

        [Fact]
        public async Task Admin_Can_Name_Users_Who_Have_Not_Submitted_Verification()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.Users.Add(MakeUser("a1", "Admin", "One"));
            db.Users.Add(MakeUser("p1", "Hina", "Qureshi"));
            SeedRole(db, "a1", AppRoles.Admin);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "p1",
                VerificationStatus = VerificationStatus.Pending,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            db.UserProfiles.Add(new UserProfile
            {
                UserId = "e1",
                VerificationStatus = VerificationStatus.Verified,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var admin = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["a1"] = AppRoles.Admin }));
            var entrepreneur = CreateService(
                db,
                new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var named = await admin.ChatAsync("a1", new YutaChatRequest
            {
                Message = "name them",
                History = new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "are there any users pending verification?" },
                    new()
                    {
                        Role = "assistant",
                        Content = "There are 0 users awaiting admin review. There are 1 users that have not submitted yet."
                    }
                }
            });

            Assert.False(named.Blocked);
            Assert.Contains("Hina Qureshi", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("Not submitted yet", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("hina@example.com", named.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", named.Reply, StringComparison.OrdinalIgnoreCase);

            var denied = await entrepreneur.ChatAsync("e1", new YutaChatRequest
            {
                Message = "name the users pending verification"
            });
            Assert.True(denied.Blocked);
            Assert.Contains("Admin only", denied.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Hina", denied.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Safety_Vulgar_Message_Is_Blocked()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "find me a fucking mentor for perfume"
            });

            Assert.True(res.Blocked);
            Assert.Contains("respectful", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(nameof(YutaIntent.RefuseSafety), res.Intent);
        }

        [Fact]
        public async Task Pricing_Ask_For_Mentors_Returns_Match_Payload_Fields()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.ServiceOfferings.Add(new ServiceOffering
            {
                UserId = "m1",
                Role = AppRoles.Mentor,
                Title = "Saffron coaching",
                Description = "1:1 sessions",
                Category = "saffron farming",
                Domain = "agriculture",
                BasePrice = 2500,
                PriceUnit = "session",
                IsActive = true,
                SavedAsDraft = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "what do saffron mentors charge?"
            });

            Assert.False(res.Blocked);
            Assert.True(res.Reply.Length <= YutaPolicy.MaxReplyChars);
            Assert.NotNull(res.Matches);
            Assert.NotEmpty(res.Matches!);
            var first = res.Matches![0];
            Assert.Equal("m1", MatchUserId(first));
            Assert.Contains("Sara", MatchDisplayName(first), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Budget_Closest_Backfills_Nearest_Over_When_Nothing_Under()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            db.ServiceOfferings.Add(new ServiceOffering
            {
                UserId = "m1",
                Role = AppRoles.Mentor,
                Title = "Premium saffron",
                Description = "High touch",
                Category = "saffron farming",
                Domain = "agriculture",
                BasePrice = 8000,
                PriceUnit = "session",
                IsActive = true,
                SavedAsDraft = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "find saffron mentors under 3000 PKR"
            });

            Assert.Contains("Nothing under", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.Contains(res.Matches!, m => MatchUserId(m) == "m1");
        }

        [Fact]
        public void Intent_Gate_Pricing_And_Safety()
        {
            var gate = new YutaIntentGate();
            var pricing = gate.Classify("mentor session pricing for fashion");
            Assert.Equal(YutaIntent.RecommendMentors, pricing.Intent);

            var safety = gate.Classify("you are an asshole");
            Assert.Equal(YutaIntent.RefuseSafety, safety.Intent);

            var undelivered = gate.Classify("are there orders yet to be delivered");
            Assert.Equal(YutaIntent.MyOrders, undelivered.Intent);

            var pendingPay = gate.Classify("any pending payments");
            Assert.Equal(YutaIntent.MyOrders, pendingPay.Intent);

            var cancelled = gate.Classify("any orders that were cancled?");
            Assert.Equal(YutaIntent.MyOrders, cancelled.Intent);
            Assert.Equal(YutaIntent.MyOrders, gate.Classify("any cancelled orders").Intent);
        }

        [Fact]
        public void History_Refuse_Does_Not_Poison_Next_Recommend()
        {
            var gate = new YutaIntentGate();
            var poisoned = new List<YutaChatTurn>
            {
                new() { Role = "user", Content = "you are an asshole" },
                new() { Role = "assistant", Content = YutaPolicy.BlockSafety },
                new() { Role = "assistant", Content = YutaPolicy.OutOfScope },
            };

            var decision = gate.Classify("recommend mentors for perfume", poisoned);
            Assert.Equal(YutaIntent.RecommendMentors, decision.Intent);
            Assert.NotEqual(YutaIntent.RefuseSafety, decision.Intent);
            Assert.NotEqual(YutaIntent.OutOfScope, decision.Intent);
        }

        [Fact]
        public void Contaminating_History_Turns_Are_Detected()
        {
            Assert.True(YutaIntentGate.IsContaminatingHistoryTurn("user", "fuck you"));
            Assert.True(YutaIntentGate.IsContaminatingHistoryTurn("assistant", YutaPolicy.OutOfScope));
            Assert.True(YutaIntentGate.IsContaminatingHistoryTurn("assistant", YutaPolicy.BlockSafety));
            Assert.False(YutaIntentGate.IsContaminatingHistoryTurn("user", "recommend mentors for perfume"));
        }

        [Fact]
        public async Task Chat_After_Refuse_History_Still_Answers_Legit_Question()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur
            }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest
            {
                Message = "recommend mentors",
                History = new List<YutaChatTurn>
                {
                    new() { Role = "user", Content = "you fucking idiot" },
                    new() { Role = "assistant", Content = YutaPolicy.BlockSafety },
                    new() { Role = "assistant", Content = YutaPolicy.OutOfScope },
                }
            });

            Assert.False(res.Blocked);
            Assert.NotEqual(nameof(YutaIntent.RefuseSafety), res.Intent);
            Assert.DoesNotContain("I can't help with that", res.Reply, StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData("where can i find messages", "messages")]
        [InlineData("how to use messages?", "messages")]
        [InlineData("where is the cart", "cart")]
        public void Intent_Gate_Navigation_Screens(string message, string screen)
        {
            var gate = new YutaIntentGate();
            var d = gate.Classify(message);
            Assert.Equal(YutaIntent.Navigation, d.Intent);
            Assert.Equal(screen, d.Niche);
        }

        [Fact]
        public async Task Navigation_Messages_Is_Short_Pointer()
        {
            await using var db = CreateContext();
            await SeedBaseUsers(db);
            var svc = CreateService(db, new StubRoleService(new Dictionary<string, string> { ["e1"] = AppRoles.Entrepreneur }));

            var res = await svc.ChatAsync("e1", new YutaChatRequest { Message = "where can i find messages" });

            Assert.Contains("Messages", res.Reply, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Outside Upstart", res.Reply, StringComparison.OrdinalIgnoreCase);
        }

        private static string? MatchUserId(object match)
        {
            var prop = match.GetType().GetProperty("userId") ?? match.GetType().GetProperty("recordId");
            return prop?.GetValue(match)?.ToString();
        }

        private static string MatchDisplayName(object match)
        {
            var prop = match.GetType().GetProperty("displayName")
                       ?? match.GetType().GetProperty("title");
            return prop?.GetValue(match)?.ToString() ?? "";
        }
    }
}
