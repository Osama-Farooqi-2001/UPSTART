using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SETUP_COURIOR_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BUSINESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    BASE_DELIVERY_FEE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_COURIOR_MASTER", x => x.USER_ID);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MARKETING_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AGENCY_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    STARTING_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MARKETING_MASTER", x => x.USER_ID);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MENTOR_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DISPLAY_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    HOURLY_RATE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    SESSION_DURATION_MIN = table.Column<int>(type: "int", nullable: false),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MENTOR_MASTER", x => x.USER_ID);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_VENDOR_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    BUSINESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NTN_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    MIN_ORDER_VALUE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_VENDOR_MASTER", x => x.USER_ID);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_COURIOR_DETAILS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ABOUT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    COVERAGE_CITIES = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    COVERAGE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VEHICLE_TYPE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MAX_WEIGHT_KG = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    SAME_DAY_AVAILABLE = table.Column<bool>(type: "bit", nullable: false),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_COURIOR_DETAILS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_COURIOR_DETAILS_SETUP_COURIOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_COURIOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_COURIOR_LISTINGS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ESTIMATED_HOURS = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_COURIOR_LISTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_COURIOR_LISTINGS_SETUP_COURIOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_COURIOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MARKETING_DETAILS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ABOUT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    MARKETING_CHANNELS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CAMPAIGN_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TARGET_INDUSTRIES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PORTFOLIO_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    WEBSITE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MARKETING_DETAILS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_MARKETING_DETAILS_SETUP_MARKETING_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_MARKETING_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MARKETING_LISTINGS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DELIVERY_DAYS = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MARKETING_LISTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_MARKETING_LISTINGS_SETUP_MARKETING_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_MARKETING_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MENTOR_DETAILS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ABOUT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EXPERTISE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    INDUSTRIES_SERVED = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LANGUAGES = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AVAILABILITY_NOTES = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    LINKEDIN_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MENTOR_DETAILS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_MENTOR_DETAILS_SETUP_MENTOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_MENTOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_MENTOR_LISTINGS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SESSION_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    SESSION_MINUTES = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_MENTOR_LISTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_MENTOR_LISTINGS_SETUP_MENTOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_MENTOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_VENDOR_DETAILS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ABOUT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    BUSINESS_ADDRESS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRODUCT_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DELIVERY_AREAS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RETURN_POLICY = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WEBSITE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PORTFOLIO_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_VENDOR_DETAILS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_VENDOR_DETAILS_SETUP_VENDOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_VENDOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_VENDOR_LISTINGS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DELIVERY_DAYS = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_VENDOR_LISTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_VENDOR_LISTINGS_SETUP_VENDOR_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_VENDOR_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_COURIOR_DETAILS_USER_ID",
                table: "SETUP_COURIOR_DETAILS",
                column: "USER_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_COURIOR_LISTINGS_USER_ID",
                table: "SETUP_COURIOR_LISTINGS",
                column: "USER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_MARKETING_DETAILS_USER_ID",
                table: "SETUP_MARKETING_DETAILS",
                column: "USER_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_MARKETING_LISTINGS_USER_ID",
                table: "SETUP_MARKETING_LISTINGS",
                column: "USER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_MENTOR_DETAILS_USER_ID",
                table: "SETUP_MENTOR_DETAILS",
                column: "USER_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_MENTOR_LISTINGS_USER_ID",
                table: "SETUP_MENTOR_LISTINGS",
                column: "USER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_VENDOR_DETAILS_USER_ID",
                table: "SETUP_VENDOR_DETAILS",
                column: "USER_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_VENDOR_LISTINGS_USER_ID",
                table: "SETUP_VENDOR_LISTINGS",
                column: "USER_ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SETUP_COURIOR_DETAILS");

            migrationBuilder.DropTable(
                name: "SETUP_COURIOR_LISTINGS");

            migrationBuilder.DropTable(
                name: "SETUP_MARKETING_DETAILS");

            migrationBuilder.DropTable(
                name: "SETUP_MARKETING_LISTINGS");

            migrationBuilder.DropTable(
                name: "SETUP_MENTOR_DETAILS");

            migrationBuilder.DropTable(
                name: "SETUP_MENTOR_LISTINGS");

            migrationBuilder.DropTable(
                name: "SETUP_VENDOR_DETAILS");

            migrationBuilder.DropTable(
                name: "SETUP_VENDOR_LISTINGS");

            migrationBuilder.DropTable(
                name: "SETUP_COURIOR_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_MARKETING_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_MENTOR_MASTER");

            migrationBuilder.DropTable(
                name: "SETUP_VENDOR_MASTER");
        }
    }
}
