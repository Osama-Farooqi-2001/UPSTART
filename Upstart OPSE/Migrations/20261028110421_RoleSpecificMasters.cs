using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <summary>
    /// Aligns EF model with role-specific master tables
    /// (master + details + LISTINGS_JSON). Schema applied via Scripts/10_Role_Master_Tables.sql.
    /// </summary>
    public partial class RoleSpecificMasters : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Tables already created/migrated by Scripts/10_Role_Master_Tables.sql.
            // Keep this migration as a model checkpoint only (idempotent).
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.SETUP_PROVIDER_LISTINGS', N'U') IS NOT NULL DROP TABLE dbo.SETUP_PROVIDER_LISTINGS;
IF OBJECT_ID(N'dbo.SETUP_PROVIDER_MASTER', N'U') IS NOT NULL DROP TABLE dbo.SETUP_PROVIDER_MASTER;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Irreversible data reshape — use Scripts/05 + seed restore if needed.
        }
    }
}
