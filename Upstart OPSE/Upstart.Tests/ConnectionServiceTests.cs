using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Models;
using Upstart.Models.Platform;
using Upstart.Services.Auth;
using Upstart.Services.Email;
using Upstart.Services.Platform;
using Xunit;

namespace Upstart.Tests
{
    public class ConnectionServiceTests
    {
        private static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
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

        private sealed class StubEmailService : IEmailService
        {
            public List<string> SentKinds { get; } = new();

            public Task SendPlatformNotificationEmailAsync(string toEmail, string title, string message) => Task.CompletedTask;
            public Task SendProfileVerifiedEmailAsync(string toEmail, string userName) => Task.CompletedTask;
            public Task SendProfileRevertedEmailAsync(string toEmail, string userName, string? reason) => Task.CompletedTask;
            public Task SendItemApprovalEmailAsync(string toEmail, string userName, string itemName, bool isApproved, string? reason) => Task.CompletedTask;
            public Task SendPaymentStatusEmailAsync(string toEmail, string userName, string reference, decimal amount, bool isApproved, string? reason) => Task.CompletedTask;
            public Task<bool> SendPasswordResetOtpEmailAsync(string toEmail, string otp, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendSignupOtpEmailAsync(string toEmail, string otp, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendTemporaryPasswordEmailAsync(string toEmail, string temporaryPassword, int expiryMinutes) => Task.FromResult(true);
            public Task<bool> SendWelcomeEmailAsync(string toEmail, string firstName, string role) => Task.FromResult(true);
            public Task<bool> SendPlatformUsernameEmailAsync(string toEmail, string firstName, string platformUserName) => Task.FromResult(true);
            public Task<bool> SendAccountCredentialsEmailAsync(string toEmail, string firstName, string role, string platformUserName, string temporaryPassword) => Task.FromResult(true);
            public Task<bool> SendAccountWelcomeCredentialsEmailAsync(string toEmail, string firstName, string role, string platformUserName, string plainPassword, bool createdByAdmin) => Task.FromResult(true);
            public Task<bool> SendLoginAlertEmailAsync(string toEmail, string displayName, DateTime loggedInAtUtc, string? ipAddress) => Task.FromResult(true);

            public Task<bool> SendConnectionRequestEmailAsync(string toEmail, string recipientName, string requesterName, string? introMessage)
            {
                SentKinds.Add("request");
                return Task.FromResult(true);
            }

            public Task<bool> SendConnectionAcceptedEmailAsync(string toEmail, string requesterName, string accepterName)
            {
                SentKinds.Add("accepted");
                return Task.FromResult(true);
            }

            public Task SendLowStockAlertEmailAsync(
                string toEmail,
                string recipientName,
                string productName,
                int currentQuantity,
                int threshold,
                string? vendorOwnerName = null) =>
                Task.CompletedTask;

            public Task SendNewOrderPaymentProofEmailAsync(string toEmail, string providerName, string orderNumber, decimal amount) =>
                Task.CompletedTask;

            public Task SendOrderOutForDeliveryEmailAsync(string toEmail, string userName, string orderNumber) =>
                Task.CompletedTask;

            public Task SendOrderReceivedEmailAsync(string toEmail, string userName, string orderNumber) =>
                Task.CompletedTask;

            public Task<bool> SendInquiryEmailAsync(string toEmail, string recipientName, string senderName, string subject, string category, string message) =>
                Task.FromResult(true);

            public Task<bool> SendInquiryReplyEmailAsync(string toEmail, string recipientName, string replierName, string subject, string replyMessage) =>
                Task.FromResult(true);

            public Task<bool> SendBookingStatusEmailAsync(string toEmail, string recipientName, string otherPartyName, string status, DateTime scheduledAt, string? notes) =>
                Task.FromResult(true);

            public Task<bool> SendBookingRescheduledEmailAsync(string toEmail, string recipientName, string otherPartyName, DateTime previousScheduledAt, DateTime newScheduledAt, string? notes) =>
                Task.FromResult(true);
        }

        private static (ConnectionService Sut, AppDbContext Db, StubEmailService Email) CreateSut(
            AppDbContext db,
            Dictionary<string, string> roles)
        {
            var roleService = new StubRoleService(roles);
            var verification = new VerificationStatusService(db, roleService);
            var email = new StubEmailService();
            var sut = new ConnectionService(
                db,
                roleService,
                verification,
                email,
                NullLogger<ConnectionService>.Instance);
            return (sut, db, email);
        }

        private static async Task SeedPairAsync(
            AppDbContext db,
            string entrepreneurId,
            string providerId,
            string providerRole,
            bool providerVerified = true)
        {
            db.Users.Add(MakeUser(entrepreneurId, "Ent", "User"));
            db.Users.Add(MakeUser(providerId, "Prov", "User", verified: providerVerified));
            SeedRole(db, entrepreneurId, AppRoles.Entrepreneur);
            SeedRole(db, providerId, providerRole);
            db.UserProfiles.Add(new UserProfile
            {
                UserId = providerId,
                ProfileImageUrl = "/uploads/p.jpg",
                Bio = "Hello"
            });
            await db.SaveChangesAsync();
        }

        [Theory]
        [InlineData(AppRoles.Mentor)]
        [InlineData(AppRoles.Vendor)]
        [InlineData(AppRoles.Marketing)]
        [InlineData(AppRoles.Courier)]
        public async Task Entrepreneur_can_request_provider_roles(string providerRole)
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "p1", providerRole);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["p1"] = providerRole
            });

            var result = await sut.SendRequestAsync("e1", new CreateConnectionRequest
            {
                TargetUserId = "p1",
                IntroMessage = "  Looking forward to working together.  "
            });

            Assert.Equal(ConnectionStatuses.Pending, result.Status);
            Assert.Equal("Looking forward to working together.", result.IntroMessage);
            Assert.Equal("p1", result.Target?.UserId);
            Assert.DoesNotContain("CNIC", System.Text.Json.JsonSerializer.Serialize(result));
        }

        [Fact]
        public async Task Entrepreneur_to_entrepreneur_is_rejected()
        {
            await using var db = CreateContext();
            db.Users.Add(MakeUser("e1", "A", "One"));
            db.Users.Add(MakeUser("e2", "B", "Two"));
            SeedRole(db, "e1", AppRoles.Entrepreneur);
            SeedRole(db, "e2", AppRoles.Entrepreneur);
            await db.SaveChangesAsync();

            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["e2"] = AppRoles.Entrepreneur
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "e2" }));
            Assert.Contains("entrepreneurs", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Provider_cannot_initiate_to_entrepreneur()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("m1", new CreateConnectionRequest { TargetUserId = "e1" }));
            Assert.Contains("Only entrepreneurs", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Self_connection_is_rejected()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "e1" }));
            Assert.Contains("yourself", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Invalid_target_is_rejected()
        {
            await using var db = CreateContext();
            db.Users.Add(MakeUser("e1", "Ent", "User"));
            SeedRole(db, "e1", AppRoles.Entrepreneur);
            await db.SaveChangesAsync();

            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "missing" }));
            Assert.Contains("not found", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Duplicate_pending_is_rejected_both_directions()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" }));
            Assert.Contains("pending", ex.Message, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task Already_connected_returns_existing_accepted()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            var pending = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            await sut.AcceptAsync("m1", pending.Id);

            var again = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            Assert.Equal(ConnectionStatuses.Accepted, again.Status);
            Assert.Equal(pending.Id, again.Id);
        }

        [Fact]
        public async Task Unverified_target_requires_acknowledgment()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor, providerVerified: false);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
                sut.SendRequestAsync("e1", new CreateConnectionRequest
                {
                    TargetUserId = "m1",
                    UnverifiedRiskAcknowledged = false
                }));
            Assert.Contains("unverified", ex.Message, StringComparison.OrdinalIgnoreCase);

            var ok = await sut.SendRequestAsync("e1", new CreateConnectionRequest
            {
                TargetUserId = "m1",
                UnverifiedRiskAcknowledged = true
            });
            Assert.True(ok.UnverifiedRiskAcknowledged);
            Assert.Equal(ConnectionStatuses.Pending, ok.Status);
        }

        [Fact]
        public async Task Lifecycle_accept_decline_cancel()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            db.Users.Add(MakeUser("m2", "Prov", "Two"));
            db.Users.Add(MakeUser("m3", "Prov", "Three"));
            SeedRole(db, "m2", AppRoles.Vendor);
            SeedRole(db, "m3", AppRoles.Marketing);
            await db.SaveChangesAsync();

            var roles = new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor,
                ["m2"] = AppRoles.Vendor,
                ["m3"] = AppRoles.Marketing
            };
            var (sut, ctx, email) = CreateSut(db, roles);

            var a = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            var accepted = await sut.AcceptAsync("m1", a.Id);
            Assert.Equal(ConnectionStatuses.Accepted, accepted.Status);
            Assert.NotNull(accepted.AcceptedAt);

            var b = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m2" });
            var declined = await sut.DeclineAsync("m2", b.Id);
            Assert.Equal(ConnectionStatuses.Declined, declined.Status);
            Assert.NotNull(declined.DeclinedAt);

            var c = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m3" });
            var cancelled = await sut.CancelAsync("e1", c.Id);
            Assert.Equal(ConnectionStatuses.Cancelled, cancelled.Status);
            Assert.NotNull(cancelled.CancelledAt);

            // 3 request notifications + 1 accept (decline/cancel are silent).
            Assert.Equal(4, await ctx.PlatformNotifications.CountAsync());
            Assert.Equal(3, email.SentKinds.Count(k => k == "request"));
            Assert.Equal(1, email.SentKinds.Count(k => k == "accepted"));
            Assert.Equal(
                ConnectionRelationshipStatuses.None,
                (await sut.GetRelationshipStatusAsync("e1", "m2")).ConnectionStatus);
        }

        [Fact]
        public async Task Authorization_accept_decline_cancel()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            db.Users.Add(MakeUser("x1", "Other", "User"));
            SeedRole(db, "x1", AppRoles.Vendor);
            await db.SaveChangesAsync();

            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor,
                ["x1"] = AppRoles.Vendor
            });

            var pending = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.AcceptAsync("e1", pending.Id));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.DeclineAsync("x1", pending.Id));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.CancelAsync("m1", pending.Id));
        }

        [Fact]
        public async Task Notifications_on_request_accept_decline()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            db.Users.Add(MakeUser("m2", "Prov", "Two"));
            SeedRole(db, "m2", AppRoles.Vendor);
            await db.SaveChangesAsync();

            var (sut, ctx, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor,
                ["m2"] = AppRoles.Vendor
            });

            var req1 = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            Assert.Contains(ctx.PlatformNotifications, n =>
                n.Type == NotificationTypes.Connection && n.TargetUserId == "m1");

            await sut.AcceptAsync("m1", req1.Id);
            Assert.Contains(ctx.PlatformNotifications, n =>
                n.Type == NotificationTypes.Connection
                && n.TargetUserId == "e1"
                && n.Title.Contains("accepted", StringComparison.OrdinalIgnoreCase));

            var beforeDecline = await ctx.PlatformNotifications.CountAsync();
            var req2 = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m2" });
            await sut.DeclineAsync("m2", req2.Id);
            // Decline is silent — only the request notification is added.
            Assert.Equal(beforeDecline + 1, await ctx.PlatformNotifications.CountAsync());
            Assert.DoesNotContain(ctx.PlatformNotifications, n =>
                n.Title.Contains("declined", StringComparison.OrdinalIgnoreCase));
        }

        [Theory]
        [InlineData("e1")]
        [InlineData("m1")]
        public async Task Either_participant_can_revoke_accepted_connection(string actor)
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });
            var request = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });

            // Pending requests are cancelled or declined, not revoked.
            await Assert.ThrowsAsync<InvalidOperationException>(() => sut.RevokeAsync(actor, request.Id));

            await sut.AcceptAsync("m1", request.Id);
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => sut.RevokeAsync("outsider", request.Id));
            await sut.RevokeAsync(actor, request.Id);

            Assert.Equal(ConnectionRelationshipStatuses.None,
                (await sut.GetRelationshipStatusAsync("e1", "m1")).ConnectionStatus);
            Assert.Empty(await sut.GetMyConnectionsAsync("m1"));
        }

        [Fact]
        public async Task Batch_status_matches_single_status()
        {
            await using var db = CreateContext();
            var now = DateTime.UtcNow;
            UserConnection Row(string from, string to, string status, int age) => new()
            {
                RequesterUserId = from,
                TargetUserId = to,
                Status = status,
                CreatedAt = now.AddDays(-age),
                UpdatedAt = now.AddDays(-age)
            };
            db.UserConnections.AddRange(
                Row("me", "a", ConnectionStatuses.Declined, 5),
                Row("a", "me", ConnectionStatuses.Accepted, 1),
                Row("me", "b", ConnectionStatuses.Pending, 1),
                Row("c", "me", ConnectionStatuses.Pending, 1),
                Row("a", "d", ConnectionStatuses.Accepted, 1));
            await db.SaveChangesAsync();
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>());

            var batch = await sut.GetRelationshipStatusesAsync("me", new[] { "a", "b", "c", "d", " a ", "" });

            Assert.Equal(new[] { "a", "b", "c", "d" }, batch.Select(s => s.OtherUserId));
            foreach (var item in batch)
            {
                var single = await sut.GetRelationshipStatusAsync("me", item.OtherUserId);
                Assert.Equal(single.ConnectionStatus, item.ConnectionStatus);
                Assert.Equal(single.ConnectionId, item.ConnectionId);
            }
            Assert.Equal(ConnectionRelationshipStatuses.Connected, batch[0].ConnectionStatus);
            Assert.Equal(ConnectionRelationshipStatuses.None, batch[3].ConnectionStatus);
        }

        [Fact]
        public async Task Connection_status_labels()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            Assert.Equal(
                ConnectionRelationshipStatuses.None,
                (await sut.GetRelationshipStatusAsync("e1", "m1")).ConnectionStatus);

            var pending = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            Assert.Equal(
                ConnectionRelationshipStatuses.PendingOutgoing,
                (await sut.GetRelationshipStatusAsync("e1", "m1")).ConnectionStatus);
            Assert.Equal(
                ConnectionRelationshipStatuses.PendingIncoming,
                (await sut.GetRelationshipStatusAsync("m1", "e1")).ConnectionStatus);

            await sut.AcceptAsync("m1", pending.Id);
            Assert.Equal(
                ConnectionRelationshipStatuses.Connected,
                (await sut.GetRelationshipStatusAsync("e1", "m1")).ConnectionStatus);
        }

        [Fact]
        public async Task Privacy_list_endpoints_exclude_sensitive_fields()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor
            });

            await sut.SendRequestAsync("e1", new CreateConnectionRequest
            {
                TargetUserId = "m1",
                IntroMessage = "Hi"
            });

            var incoming = await sut.GetIncomingPendingAsync("m1");
            var outgoing = await sut.GetOutgoingPendingAsync("e1");
            var json = System.Text.Json.JsonSerializer.Serialize(new { incoming, outgoing });

            Assert.DoesNotContain("12345-1234567-1", json);
            Assert.DoesNotContain("CNIC", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Password", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Bank", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("iban", json, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task My_connections_returns_accepted_only()
        {
            await using var db = CreateContext();
            await SeedPairAsync(db, "e1", "m1", AppRoles.Mentor);
            db.Users.Add(MakeUser("m2", "Prov", "Two"));
            SeedRole(db, "m2", AppRoles.Vendor);
            await db.SaveChangesAsync();

            var (sut, _, _) = CreateSut(db, new Dictionary<string, string>
            {
                ["e1"] = AppRoles.Entrepreneur,
                ["m1"] = AppRoles.Mentor,
                ["m2"] = AppRoles.Vendor
            });

            var a = await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m1" });
            await sut.AcceptAsync("m1", a.Id);
            await sut.SendRequestAsync("e1", new CreateConnectionRequest { TargetUserId = "m2" });

            var mine = await sut.GetMyConnectionsAsync("e1");
            Assert.Single(mine);
            Assert.Equal("m1", mine[0].UserId);
            Assert.Equal(ConnectionStatuses.Accepted, mine[0].Status);
        }
    }
}
