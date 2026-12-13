using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SETUP_PLATFORM_MASTER",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsProfileVerified = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_PLATFORM_MASTER", x => x.UserId);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_ROLES_MASTER",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_ROLES_MASTER", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USERS_PERSONAL_MASTER",
                columns: table => new
                {
                    Id = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MiddleName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Address2 = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    CNIC = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: false),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USERS_PERSONAL_MASTER", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USER_ROLE_CLAIMS",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USER_ROLE_CLAIMS", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SETUP_USER_ROLE_CLAIMS_SETUP_ROLES_MASTER_RoleId",
                        column: x => x.RoleId,
                        principalTable: "SETUP_ROLES_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USER_CLAIMS_MASTER",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USER_CLAIMS_MASTER", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SETUP_USER_CLAIMS_MASTER_SETUP_USERS_PERSONAL_MASTER_UserId",
                        column: x => x.UserId,
                        principalTable: "SETUP_USERS_PERSONAL_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USER_TOKENS_MASTER",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USER_TOKENS_MASTER", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_SETUP_USER_TOKENS_MASTER_SETUP_USERS_PERSONAL_MASTER_UserId",
                        column: x => x.UserId,
                        principalTable: "SETUP_USERS_PERSONAL_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USERS_NET_LOGIN_MASTER",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USERS_NET_LOGIN_MASTER", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_SETUP_USERS_NET_LOGIN_MASTER_SETUP_USERS_PERSONAL_MASTER_UserId",
                        column: x => x.UserId,
                        principalTable: "SETUP_USERS_PERSONAL_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_USERS_ROLES_MASTER",
                columns: table => new
                {
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    RoleId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_USERS_ROLES_MASTER", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_SETUP_USERS_ROLES_MASTER_SETUP_ROLES_MASTER_RoleId",
                        column: x => x.RoleId,
                        principalTable: "SETUP_ROLES_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_SETUP_USERS_ROLES_MASTER_SETUP_USERS_PERSONAL_MASTER_UserId",
                        column: x => x.UserId,
                        principalTable: "SETUP_USERS_PERSONAL_MASTER",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "SETUP_ROLES_MASTER",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_USER_CLAIMS_MASTER_UserId",
                table: "SETUP_USER_CLAIMS_MASTER",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_USER_ROLE_CLAIMS_RoleId",
                table: "SETUP_USER_ROLE_CLAIMS",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_USERS_NET_LOGIN_MASTER_UserId",
                table: "SETUP_USERS_NET_LOGIN_MASTER",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "SETUP_USERS_PERSONAL_MASTER",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "SETUP_USERS_PERSONAL_MASTER",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_USERS_ROLES_MASTER_RoleId",
                table: "SETUP_USERS_ROLES_MASTER",
                column: "RoleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SETUP_PLATFORM_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_USER_CLAIMS_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_USER_ROLE_CLAIMS");

            migrationBuilder.DropTable(
                name: "SETUP_USER_TOKENS_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_USERS_NET_LOGIN_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_USERS_ROLES_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_ROLES_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_USERS_PERSONAL_MASTER");
        }
    }
}
