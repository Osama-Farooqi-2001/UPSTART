using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public class RoleMasterSyncServiceTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
                .Options;
            return new AppDbContext(options);
        }

        private static async Task SeedUserAsync(
            AppDbContext db,
            string id,
            string role,
            string first,
            string last,
            string? category = null,
            string? domain = null,
            string? bio = null,
            string? address = null,
            bool complete = true)
        {
            db.Users.Add(new ApplicationUser
            {
                Id = id,
                UserName = $"{first}.{last}".ToLowerInvariant(),
                NormalizedUserName = $"{first}.{last}".ToUpperInvariant(),
                Email = $"{first}.{last}@example.com",
                NormalizedEmail = $"{first}.{last}@EXAMPLE.COM".ToUpperInvariant(),
                FirstName = first,
                LastName = last,
                Address = address,
                CNIC = "12345-1234567-1",
                DateOfBirth = new DateTime(1990, 1, 1),
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            });
            db.SetupPlatformMaster.Add(new SetupPlatformMaster
            {
                UserId = id,
                UserName = $"{first}.{last}".ToLowerInvariant(),
                RoleId = Guid.NewGuid().ToString("N"),
                RoleName = role,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = "test",
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            });
            db.UserProfiles.Add(new UserProfile
            {
                UserId = id,
                Bio = bio,
                Category = category,
                Domain = domain,
                VerificationStatus = VerificationStatus.Pending,
                IsProfileComplete = complete,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }

        [Fact]
        public async Task SyncUser_Writes_Vendor_And_Mentor_From_Real_Profile()
        {
            await using var db = CreateContext();
            await SeedUserAsync(db, "v1", AppRoles.Vendor, "Muhammad", "Fahad",
                category: "Fashion & Apparel", domain: "Retail & Wholesale",
                bio: "Apparel vendor", address: "Karachi, Pakistan");
            await SeedUserAsync(db, "m1", AppRoles.Mentor, "Bilal", "Pasha",
                bio: "I mentor founders", address: "Lahore, Pakistan");
            db.SetupVendorMaster.Add(new Entities.Providers.SetupVendorMaster
            {
                UserId = "USR-VND-001",
                BusinessName = "Dummy Vendor",
                PrimaryCategory = "Dummy",
                CreatedBy = "seed",
                CreatedDate = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            var sync = new RoleMasterSyncService(db, NullLogger<RoleMasterSyncService>.Instance);
            var result = await sync.SyncAllAsync();

            Assert.Equal(2, result.Synced);
            Assert.Equal(1, result.OrphansRemoved);

            var vendor = await db.SetupVendorMaster.SingleAsync();
            Assert.Equal("v1", vendor.UserId);
            Assert.Equal("Muhammad Fahad", vendor.BusinessName);
            Assert.Equal("Fashion & Apparel", vendor.PrimaryCategory);
            Assert.Equal("Retail & Wholesale", vendor.PrimaryDomain);
            Assert.Equal("Karachi", vendor.City);
            Assert.Equal("Pakistan", vendor.Country);
            Assert.True(vendor.IsSearchable);

            var mentor = await db.SetupMentorMaster.SingleAsync();
            Assert.Equal("m1", mentor.UserId);
            Assert.Equal("Bilal Pasha", mentor.DisplayName);
            Assert.Equal("Mentoring", mentor.PrimaryCategory);
            Assert.Contains("mentor", mentor.About!, StringComparison.OrdinalIgnoreCase);

            Assert.Empty(await db.SetupMarketingMaster.ToListAsync());
            Assert.Empty(await db.SetupCouriorMaster.ToListAsync());
        }

        [Fact]
        public async Task Entrepreneur_Is_Not_Written_To_Role_Masters()
        {
            await using var db = CreateContext();
            await SeedUserAsync(db, "e1", AppRoles.Entrepreneur, "Sara", "Khan");
            var sync = new RoleMasterSyncService(db, NullLogger<RoleMasterSyncService>.Instance);

            await sync.SyncUserAsync("e1");

            Assert.Empty(await db.SetupVendorMaster.ToListAsync());
            Assert.Empty(await db.SetupMentorMaster.ToListAsync());
            Assert.Empty(await db.SetupMarketingMaster.ToListAsync());
            Assert.Empty(await db.SetupCouriorMaster.ToListAsync());
        }
    }
}
