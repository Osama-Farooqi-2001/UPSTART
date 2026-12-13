using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <inheritdoc />
    public partial class PlatformFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PLATFORM_MENTOR_BOOKINGS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntrepreneurUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    MentorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ScheduledAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_MENTOR_BOOKINGS", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_NOTIFICATIONS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Type = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TargetRole = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    TargetUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_NOTIFICATIONS", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_SERVICE_OFFERINGS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Domain = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BasePrice = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    PriceUnit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_SERVICE_OFFERINGS", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_USER_BOOKMARKS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BookmarkedUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_USER_BOOKMARKS", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_USER_PROFILES",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Bio = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DisplayPhone = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ProfileImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CnicDocumentUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NtnNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Domain = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    HourlyRate = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    AverageRating = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    ReviewCount = table.Column<int>(type: "int", nullable: false),
                    VerificationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VerifiedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedByAdminId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VerificationNotes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsProfileComplete = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_USER_PROFILES", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_USER_NOTIFICATIONS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IsRead = table.Column<bool>(type: "bit", nullable: false),
                    ReadAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_USER_NOTIFICATIONS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PLATFORM_USER_NOTIFICATIONS_PLATFORM_NOTIFICATIONS_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "PLATFORM_NOTIFICATIONS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_SERVICE_PRICING",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceOfferingId = table.Column<int>(type: "int", nullable: false),
                    TierName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", nullable: false),
                    DeliveryDays = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_SERVICE_PRICING", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PLATFORM_SERVICE_PRICING_PLATFORM_SERVICE_OFFERINGS_ServiceOfferingId",
                        column: x => x.ServiceOfferingId,
                        principalTable: "PLATFORM_SERVICE_OFFERINGS",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_SERVICE_PRICING_ServiceOfferingId",
                table: "PLATFORM_SERVICE_PRICING",
                column: "ServiceOfferingId");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_BOOKMARKS_UserId_BookmarkedUserId",
                table: "PLATFORM_USER_BOOKMARKS",
                columns: new[] { "UserId", "BookmarkedUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_NOTIFICATIONS_NotificationId",
                table: "PLATFORM_USER_NOTIFICATIONS",
                column: "NotificationId");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_NOTIFICATIONS_UserId_NotificationId",
                table: "PLATFORM_USER_NOTIFICATIONS",
                columns: new[] { "UserId", "NotificationId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PLATFORM_MENTOR_BOOKINGS");

            migrationBuilder.DropTable(
                name: "PLATFORM_SERVICE_PRICING");

            migrationBuilder.DropTable(
                name: "PLATFORM_USER_BOOKMARKS");

            migrationBuilder.DropTable(
                name: "PLATFORM_USER_NOTIFICATIONS");

            migrationBuilder.DropTable(
                name: "PLATFORM_USER_PROFILES");

            migrationBuilder.DropTable(
                name: "PLATFORM_SERVICE_OFFERINGS");

            migrationBuilder.DropTable(
                name: "PLATFORM_NOTIFICATIONS");
        }
    }
}
