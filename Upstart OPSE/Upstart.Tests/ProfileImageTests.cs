using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public sealed class ProfileImageTests : IDisposable
    {
        private const string UserId = "m1";
        private static readonly byte[] Png = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        private static readonly byte[] Gif = { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 };

        private readonly string _root = Directory.CreateTempSubdirectory("upstart-images-").FullName;
        private readonly AppDbContext _db = new(
            new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString("N")).Options);
        private readonly StubEnvironment _env;
        private readonly ProfileService _sut;

        public ProfileImageTests()
        {
            _env = new StubEnvironment { ContentRootPath = _root, WebRootPath = Path.Combine(_root, "wwwroot") };

            var roles = new StubRoleService();
            _sut = new ProfileService(
                _db,
                roles,
                emailService: null!,
                new VerificationStatusService(_db, roles),
                new ProfileRequirementsService(),
                superAdminGuard: null!,
                connectionService: null!,
                new RoleMasterSyncService(_db, NullLogger<RoleMasterSyncService>.Instance),
                NullLogger<ProfileService>.Instance);

            _db.Users.Add(new ApplicationUser
            {
                Id = UserId,
                UserName = "ada",
                Email = "ada@example.com",
                FirstName = "Ada",
                LastName = "Lovelace",
                CNIC = "12345-1234567-1",
                DateOfBirth = new DateTime(1990, 1, 1),
                IsActive = true,
                CreatedDate = DateTime.UtcNow
            });
            _db.SetupPlatformMaster.Add(new SetupPlatformMaster
            {
                UserId = UserId,
                UserName = "ada",
                RoleId = "r1",
                RoleName = AppRoles.Mentor,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = "test",
                ConcurrencyStamp = "c1"
            });
            _db.UserProfiles.Add(new UserProfile
            {
                UserId = UserId,
                ProfileImageUrl = "/uploads/profiles/ada.png",
                CnicDocumentUrl = "documents/m1/front.pdf",
                CnicBackDocumentUrl = "documents/m1/back.pdf",
                IsProfileComplete = true
            });
            _db.SaveChanges();
        }

        public void Dispose()
        {
            _db.Dispose();
            Directory.Delete(_root, recursive: true);
        }

        private static IFormFile FormFile(byte[] bytes, string name, string contentType) =>
            new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name)
            {
                Headers = new HeaderDictionary(),
                ContentType = contentType
            };

        [Theory]
        [InlineData("cover.png", "image/png", false)]
        [InlineData("cover.gif", "image/gif", true)]
        public async Task Banner_is_stored_and_publicly_visible(string name, string contentType, bool gif)
        {
            var bytes = gif ? Gif : Png;

            var url = await _sut.UploadBannerImageAsync(UserId, FormFile(bytes, name, contentType), _env);

            Assert.StartsWith("/uploads/banners/", url);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(_env.WebRootPath, url.TrimStart('/'))));

            var publicProfile = Assert.IsType<PublicProfileDto>(await _sut.GetPublicProfileAsync(UserId));
            Assert.Equal(url, publicProfile.BannerImageUrl);
            Assert.Equal("/uploads/profiles/ada.png", publicProfile.ProfileImageUrl);
            Assert.Equal(url, (await _db.SetupMentorMaster.SingleAsync()).CoverImageUrl);
        }

        [Theory]
        [InlineData("cover.svg", "image/svg+xml")]
        [InlineData("cover.html", "text/html")]
        [InlineData("cover.png", "image/png")] // GIF bytes disguised as PNG
        public async Task Banner_rejects_unsupported_or_mislabelled_files(string name, string contentType)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _sut.UploadBannerImageAsync(UserId, FormFile(Gif, name, contentType), _env));

            Assert.Null((await _db.UserProfiles.SingleAsync()).BannerImageUrl);
        }

        [Fact]
        public async Task Banner_over_five_megabytes_is_rejected()
        {
            var bytes = new byte[5 * 1024 * 1024 + 1];
            Png.CopyTo(bytes, 0);

            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _sut.UploadBannerImageAsync(UserId, FormFile(bytes, "cover.png", "image/png"), _env));
        }

        [Fact]
        public async Task Profile_picture_still_rejects_gif()
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _sut.UploadProfileImageAsync(UserId, FormFile(Gif, "me.gif", "image/gif"), _env));
        }

        [Fact]
        public async Task Removing_picture_clears_it_and_reopens_profile_completion()
        {
            await _sut.RemoveProfileImageAsync(UserId);

            var profile = await _db.UserProfiles.SingleAsync();
            Assert.Null(profile.ProfileImageUrl);
            Assert.False(profile.IsProfileComplete);
            Assert.Null((await _db.SetupMentorMaster.SingleAsync()).ProfileImageUrl);
        }

        private sealed class StubRoleService : IRoleService
        {
            public Task<string> GetUserRoleAsync(string userId) => Task.FromResult(AppRoles.Mentor);
            public Task<bool> IsSuperAdminAsync(string userId) => Task.FromResult(false);
            public bool IsConfiguredSuperAdmin(string? userNameOrEmailOrId) => false;
            public string GetDashboardRoute(string role) => "/";
        }

        private sealed class StubEnvironment : IWebHostEnvironment
        {
            public string WebRootPath { get; set; } = string.Empty;
            public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
            public string ApplicationName { get; set; } = "Upstart.Tests";
            public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
            public string ContentRootPath { get; set; } = string.Empty;
            public string EnvironmentName { get; set; } = "Test";
        }
    }
}
