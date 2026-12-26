using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Upstart.Constants;
using Upstart.Entities;
using Upstart.Entities.Providers;
using Upstart.Models;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {

    }

    public DbSet<SetupPlatformMaster> SetupPlatformMaster { get; set; } = null!;
    public DbSet<UserProfile> UserProfiles { get; set; } = null!;
    public DbSet<PlatformNotification> PlatformNotifications { get; set; } = null!;
    public DbSet<UserNotification> UserNotifications { get; set; } = null!;
    public DbSet<ServiceOffering> ServiceOfferings { get; set; } = null!;
    public DbSet<ServicePricingTier> ServicePricingTiers { get; set; } = null!;
    public DbSet<UserBookmark> UserBookmarks { get; set; } = null!;
    public DbSet<UserConnection> UserConnections { get; set; } = null!;
    public DbSet<MentorBooking> MentorBookings { get; set; } = null!;
    public DbSet<SignupEmailOtp> SignupEmailOtps { get; set; } = null!;
    public DbSet<PendingSignup> PendingSignups { get; set; } = null!;
    public DbSet<ProviderPaymentDetails> ProviderPaymentDetails { get; set; } = null!;
    public DbSet<Bank> Banks { get; set; } = null!;
    public DbSet<TemporaryCredential> TemporaryCredentials { get; set; } = null!;
    public DbSet<PasswordResetSession> PasswordResetSessions { get; set; } = null!;
    public DbSet<VerificationRejection> VerificationRejections { get; set; } = null!;

    public DbSet<MarketplaceItem> MarketplaceItems { get; set; } = null!;
    public DbSet<InventoryImage> InventoryImages { get; set; } = null!;
    public DbSet<InventoryTransaction> InventoryTransactions { get; set; } = null!;
    public DbSet<MarketplaceProductCategory> MarketplaceProductCategories { get; set; } = null!;
    public DbSet<MarketplaceBrand> MarketplaceBrands { get; set; } = null!;
    public DbSet<ProductApprovalHistory> ProductApprovalHistories { get; set; } = null!;
    public DbSet<ProductActivityLog> ProductActivityLogs { get; set; } = null!;
    public DbSet<ProductVariant> ProductVariants { get; set; } = null!;
    public DbSet<PlatformOrder> PlatformOrders { get; set; } = null!;
    public DbSet<OrderLineItem> OrderLineItems { get; set; } = null!;
    public DbSet<PaymentProof> PaymentProofs { get; set; } = null!;
    public DbSet<OrderAuditLog> OrderAuditLogs { get; set; } = null!;
    public DbSet<StripeWebhookEvent> StripeWebhookEvents { get; set; } = null!;
    public DbSet<MarketplaceCartItem> MarketplaceCartItems { get; set; } = null!;
    public DbSet<StockAlertState> StockAlertStates { get; set; } = null!;
    public DbSet<PlatformConversation> PlatformConversations { get; set; } = null!;
    public DbSet<PlatformMessage> PlatformMessages { get; set; } = null!;

    public DbSet<SetupMentorMaster> SetupMentorMaster { get; set; } = null!;
    public DbSet<SetupVendorMaster> SetupVendorMaster { get; set; } = null!;
    public DbSet<SetupMarketingMaster> SetupMarketingMaster { get; set; } = null!;
    public DbSet<SetupCouriorMaster> SetupCouriorMaster { get; set; } = null!;

    public DbSet<YutaKnowledgeChunk> YutaKnowledgeChunks { get; set; } = null!;

    public DbSet<PlatformInquiry> PlatformInquiries { get; set; } = null!;
    public DbSet<PlatformInquiryReply> PlatformInquiryReplies { get; set; } = null!;
    public DbSet<PlatformInquiryRead> PlatformInquiryReads { get; set; } = null!;
    public DbSet<MentorWeeklyTemplate> MentorWeeklyTemplates { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("SETUP_USERS_PERSONAL_MASTER");
            entity.Ignore(u => u.IsSuperAdmin);
        });
        // SETUP_ROLES_MASTER has trg_SETUP_ROLES_MASTER_CanonicalOnly — EF must not use OUTPUT.
        builder.Entity<IdentityRole>().ToTable("SETUP_ROLES_MASTER", tb =>
        {
            tb.HasTrigger("trg_SETUP_ROLES_MASTER_CanonicalOnly");
        });
        builder.Entity<IdentityUserRole<string>>().ToTable("SETUP_USERS_ROLES_MASTER");
        builder.Entity<IdentityUserClaim<string>>().ToTable("SETUP_USER_CLAIMS_MASTER");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("SETUP_USER_ROLE_CLAIMS");
        builder.Entity<IdentityUserLogin<string>>().ToTable("SETUP_USERS_NET_LOGIN_MASTER");
        builder.Entity<IdentityUserToken<string>>().ToTable("SETUP_USER_TOKENS_MASTER");

        // SETUP_PLATFORM_MASTER has TRG_PLATFORM_ADMIN_VERIFY_USER (AFTER INSERT).
        // Opening Messages creates the Upstart Support platform row; without HasTrigger,
        // EF Core's OUTPUT clause throws DbUpdateException on that insert.
        builder.Entity<SetupPlatformMaster>(entity =>
        {
            entity.ToTable("SETUP_PLATFORM_MASTER", tb =>
            {
                tb.HasTrigger("TRG_PLATFORM_ADMIN_VERIFY_USER");
            });
            entity.HasKey(p => p.UserId);
            entity.Ignore(p => p.ModifiedDate);
            entity.Property(p => p.IsRejected).HasDefaultValue(false);
        });

        builder.Entity<UserProfile>(entity =>
        {
            entity.HasKey(p => p.UserId);
            entity.Property(p => p.ProfileCompletedAt);
        });

        builder.Entity<ProviderPaymentDetails>(entity =>
        {
            entity.ToTable("PROVIDER_PAYMENT_DETAILS");
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.UserId);
        });

        builder.Entity<Bank>(entity =>
        {
            entity.ToTable("BANK_MASTER");
            entity.HasKey(b => b.BankId);
            entity.HasIndex(b => b.BankName).IsUnique();
            entity.Property(b => b.BankName).IsRequired().HasMaxLength(150).IsUnicode(false);
            entity.Property(b => b.CreatedBy).HasMaxLength(100).IsUnicode(false).HasDefaultValue("System");
            entity.Property(b => b.CreatedDate).HasDefaultValueSql("GETDATE()");
        });

        builder.Entity<VerificationRejection>(entity =>
        {
            entity.ToTable("PLATFORM_VERIFICATION_REJECTIONS");
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => new { r.UserId, r.RejectedAtUtc });
        });

        // One active booking per mentor per slot (mirrors UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot in Scripts/15).
        builder.Entity<MentorBooking>(entity =>
        {
            entity.HasIndex(b => new { b.MentorUserId, b.ScheduledAt })
                .IsUnique()
                .HasDatabaseName("UX_PLATFORM_MENTOR_BOOKINGS_ActiveSlot")
                .HasFilter("[Status] <> N'Cancelled' AND [Status] <> N'Rejected' AND [Status] <> N'Expired'");
        });

        builder.Entity<PlatformInquiryRead>(entity =>
        {
            entity.HasKey(r => new { r.InquiryId, r.UserId });
        });

        builder.Entity<UserNotification>()
            .HasIndex(n => new { n.UserId, n.NotificationId })
            .IsUnique();

        builder.Entity<UserBookmark>()
            .HasIndex(b => new { b.UserId, b.BookmarkedUserId })
            .IsUnique();

        builder.Entity<UserConnection>(entity =>
        {
            entity.HasIndex(c => c.RequesterUserId);
            entity.HasIndex(c => c.TargetUserId);
            entity.HasIndex(c => c.Status);
            entity.HasIndex(c => new { c.RequesterUserId, c.TargetUserId, c.Status });
            // One open Pending request per directed pair (application also blocks reverse Pending).
            entity.HasIndex(c => new { c.RequesterUserId, c.TargetUserId }, "IX_PLATFORM_USER_CONNECTIONS_Pending_Pair")
                .IsUnique()
                .HasFilter($"[{nameof(UserConnection.Status)}] = '{ConnectionStatuses.Pending}'");
            // One Accepted relationship per directed pair.
            entity.HasIndex(c => new { c.RequesterUserId, c.TargetUserId }, "IX_PLATFORM_USER_CONNECTIONS_Accepted_Pair")
                .IsUnique()
                .HasFilter($"[{nameof(UserConnection.Status)}] = '{ConnectionStatuses.Accepted}'");
        });

        builder.Entity<ServicePricingTier>().HasOne(t => t.ServiceOffering).WithMany(o => o.PricingTiers).HasForeignKey(t => t.ServiceOfferingId).OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ServiceOffering>().Property(o => o.SavedAsDraft).HasColumnName("saved_asdraft").HasDefaultValue(true);

        builder.Entity<MarketplaceItem>(entity =>
        {
            entity.Property(i => i.InitialQuantity).HasDefaultValue(100);
            
            entity.Property(i => i.Currency).HasMaxLength(3).HasDefaultValue("PKR");
            
            entity.Property(i => i.ProductType).HasMaxLength(30).HasDefaultValue("Simple");
            
            entity.Property(i => i.RowVersion).IsRowVersion();
            
            entity.HasMany(i => i.Images).WithOne(img => img.Product).HasForeignKey(img => img.ProductId).OnDelete(DeleteBehavior.Cascade);
            
            entity.HasMany(i => i.Transactions)
                .WithOne(t => t.Product)
                .HasForeignKey(t => t.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            
            entity.HasMany(i => i.ApprovalHistory).WithOne(h => h.Product).HasForeignKey(h => h.ProductId).OnDelete(DeleteBehavior.Cascade);
            
            entity.HasMany(i => i.ActivityLogs).WithOne(a => a.Product).HasForeignKey(a => a.ProductId).OnDelete(DeleteBehavior.Cascade);
            
            entity.HasMany(i => i.Variants).WithOne(v => v.Product).HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
            
            entity.HasOne(i => i.Category).WithMany().HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(i => i.Subcategory).WithMany().HasForeignKey(i => i.SubcategoryId).OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(i => i.Brand).WithMany().HasForeignKey(i => i.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MarketplaceProductCategory>(entity =>
        {
            entity.HasOne(c => c.Parent).WithMany(c => c.Children).HasForeignKey(c => c.ParentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MarketplaceBrand>(entity =>
        {
            entity.HasIndex(b => b.Name);
        });

        builder.Entity<ProductVariant>(entity =>
        {
            entity.HasIndex(v => new { v.ProductId, v.Sku });
        });

        builder.Entity<PlatformOrder>(entity =>
        {
            entity.HasMany(o => o.LineItems).WithOne(l => l.Order).HasForeignKey(l => l.OrderId).OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(o => o.PaymentProofs).WithOne(p => p.Order).HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(o => o.AuditLogs).WithOne(a => a.Order).HasForeignKey(a => a.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MarketplaceCartItem>(entity =>
        {
            entity.ToTable("MARKETPLACE_CART_ITEMS");

            entity.HasKey(c => c.Id);
            
            entity.HasIndex(c => new { c.UserId, c.ProductId }).IsUnique();
        });

        builder.Entity<StockAlertState>(entity =>
        {
            entity.ToTable("STOCK_ALERT_STATE");

            entity.HasKey(s => s.ProductId);
        });

        builder.Entity<PlatformConversation>(entity =>
        {
            entity.HasIndex(c => new { c.ParticipantAId, c.ParticipantBId }).IsUnique();

            entity.HasMany(c => c.Messages).WithOne(m => m.Conversation).HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SetupMentorMaster>(e =>
        {
            e.HasKey(m => m.UserId);
            e.HasIndex(m => new { m.IsActive, m.IsSearchable });
            e.Ignore(m => m.Listings);
        });
        builder.Entity<SetupVendorMaster>(e =>
        {
            e.HasKey(m => m.UserId);
            e.HasIndex(m => new { m.IsActive, m.IsSearchable });
            e.Ignore(m => m.Listings);
        });
        builder.Entity<SetupMarketingMaster>(e =>
        {
            e.HasKey(m => m.UserId);
            e.HasIndex(m => new { m.IsActive, m.IsSearchable });
            e.Ignore(m => m.Listings);
        });
        builder.Entity<SetupCouriorMaster>(e =>
        {
            e.HasKey(m => m.UserId);
            e.HasIndex(m => new { m.IsActive, m.IsSearchable });
            e.Ignore(m => m.Listings);
        });

        builder.Entity<YutaKnowledgeChunk>(e =>
        {
            e.HasIndex(c => new { c.SourceType, c.SourceId, c.ChunkIndex })
                .IsUnique()
                .HasDatabaseName("UX_YUTA_KNOWLEDGE_CHUNKS_Source");
            e.HasIndex(c => new { c.IsPublic, c.Role })
                .HasDatabaseName("IX_YUTA_KNOWLEDGE_CHUNKS_Public_Role");
        });

        builder.Entity<StripeWebhookEvent>(entity =>
        {
            entity.ToTable("STRIPE_WEBHOOK_EVENTS");
            entity.HasKey(e => e.EventId);
            entity.HasIndex(e => e.OrderId);
        });
    }
}
