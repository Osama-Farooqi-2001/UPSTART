using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    public partial class AddUserConnections : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PLATFORM_USER_CONNECTIONS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RequesterUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TargetUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IntroMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UnverifiedRiskAcknowledged = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AcceptedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeclinedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_USER_CONNECTIONS", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_Accepted_Pair",
                table: "PLATFORM_USER_CONNECTIONS",
                columns: new[] { "RequesterUserId", "TargetUserId" },
                unique: true,
                filter: "[Status] = 'Accepted'");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_Pending_Pair",
                table: "PLATFORM_USER_CONNECTIONS",
                columns: new[] { "RequesterUserId", "TargetUserId" },
                unique: true,
                filter: "[Status] = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_RequesterUserId",
                table: "PLATFORM_USER_CONNECTIONS",
                column: "RequesterUserId");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_RequesterUserId_TargetUserId_Status",
                table: "PLATFORM_USER_CONNECTIONS",
                columns: new[] { "RequesterUserId", "TargetUserId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_Status",
                table: "PLATFORM_USER_CONNECTIONS",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_USER_CONNECTIONS_TargetUserId",
                table: "PLATFORM_USER_CONNECTIONS",
                column: "TargetUserId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PLATFORM_USER_CONNECTIONS");
        }
    }
}
