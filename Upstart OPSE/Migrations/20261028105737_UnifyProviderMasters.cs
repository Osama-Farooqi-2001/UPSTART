using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Upstart.Migrations
{
    /// <inheritdoc />
    public partial class UnifyProviderMasters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<string>(
                name: "FeaturesJson",
                table: "PLATFORM_SERVICE_PRICING",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "saved_asdraft",
                table: "PLATFORM_SERVICE_OFFERINGS",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "ORDER_MASTER",
                columns: table => new
                {
                    ORDER_ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ORDER_NUMBER = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    BUYER_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PROVIDER_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PROVIDER_ROLE = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LISTING_ID = table.Column<int>(type: "int", nullable: false),
                    LISTING_TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LISTING_DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    PRICE_SNAPSHOT = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    QUANTITY = table.Column<int>(type: "int", nullable: false),
                    TOTAL_AMOUNT = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PAYMENT_METHOD = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MENTOR_BOOKING_ID = table.Column<int>(type: "int", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UPDATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PAYMENT_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FULFILLMENT_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    SHIPPING_ADDRESS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    COURIER_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ORDER_TYPE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    NOTES = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsCancelled = table.Column<bool>(type: "bit", nullable: true),
                    STRIPE_PAYMENT_INTENT_ID = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    STRIPE_CHECKOUT_SESSION_ID = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    INVOICE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    INVOICE_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CANCELLATION_REASON = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CANCELLED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CANCELLED_BY_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PAYMENT_VERIFICATION_DEADLINE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PAYMENT_REMINDER_SENT_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PAYMENT_VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDER_MASTER", x => x.ORDER_ID);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_CONVERSATIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PARTICIPANT_A_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    PARTICIPANT_B_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LAST_MESSAGE_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IS_SUPPORT_THREAD = table.Column<bool>(type: "bit", nullable: false),
                    IS_PINNED = table.Column<bool>(type: "bit", nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_CONVERSATIONS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_PROVIDER_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ROLE_NAME = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DISPLAY_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NTN_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    SESSION_DURATION_MIN = table.Column<int>(type: "int", nullable: false),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ABOUT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EXPERTISE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    INDUSTRIES_SERVED = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LANGUAGES = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    AVAILABILITY_NOTES = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    LINKEDIN_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BUSINESS_ADDRESS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRODUCT_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    DELIVERY_AREAS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RETURN_POLICY = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    WEBSITE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PORTFOLIO_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MARKETING_CHANNELS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CAMPAIGN_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TARGET_INDUSTRIES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVERAGE_CITIES = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    COVERAGE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VEHICLE_TYPE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MAX_WEIGHT_KG = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    SAME_DAY_AVAILABLE = table.Column<bool>(type: "bit", nullable: false),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_PROVIDER_MASTER", x => x.USER_ID);
                });

            migrationBuilder.CreateTable(
                name: "VENDOR_PRODUCTS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VENDOR_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CATEGORY_ID = table.Column<int>(type: "int", nullable: true),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    QUANTITY = table.Column<int>(type: "int", nullable: false),
                    INITIAL_QUANTITY = table.Column<int>(type: "int", nullable: false, defaultValue: 100),
                    RESERVED_QUANTITY = table.Column<int>(type: "int", nullable: false),
                    STOCK_THRESHOLD = table.Column<int>(type: "int", nullable: false),
                    STATUS = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UPDATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false),
                    WHOLESALE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    UNIT_OF_MEASURE = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VENDOR_PRODUCTS", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ORDER_AUDIT_LOG",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ORDER_ID = table.Column<int>(type: "int", nullable: false),
                    ACTION = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    DETAILS = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ACTOR_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CREATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDER_AUDIT_LOG", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ORDER_AUDIT_LOG_ORDER_MASTER_ORDER_ID",
                        column: x => x.ORDER_ID,
                        principalTable: "ORDER_MASTER",
                        principalColumn: "ORDER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ORDER_LINE_ITEMS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ORDER_ID = table.Column<int>(type: "int", nullable: false),
                    PRODUCT_ID = table.Column<int>(type: "int", nullable: true),
                    PRODUCT_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SKU = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    UNIT_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    QUANTITY = table.Column<int>(type: "int", nullable: false),
                    LINE_TOTAL = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    LISTING_ID = table.Column<int>(type: "int", nullable: true),
                    PACKAGE_ID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORDER_LINE_ITEMS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ORDER_LINE_ITEMS_ORDER_MASTER_ORDER_ID",
                        column: x => x.ORDER_ID,
                        principalTable: "ORDER_MASTER",
                        principalColumn: "ORDER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PAYMENT_PROOF_MASTER",
                columns: table => new
                {
                    PAYMENT_PROOF_ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ORDER_ID = table.Column<int>(type: "int", nullable: false),
                    UPLOADED_BY_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FILE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    NOTES = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ADMIN_COMMENT = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UPLOADED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    STATUS = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    REVIEWED_BY_USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    REVIEWED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    TRANSACTION_REFERENCE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    AMOUNT = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    CONTENT_TYPE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ORIGINAL_FILE_NAME = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PAYMENT_PROOF_MASTER", x => x.PAYMENT_PROOF_ID);
                    table.ForeignKey(
                        name: "FK_PAYMENT_PROOF_MASTER_ORDER_MASTER_ORDER_ID",
                        column: x => x.ORDER_ID,
                        principalTable: "ORDER_MASTER",
                        principalColumn: "ORDER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PLATFORM_MESSAGES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CONVERSATION_ID = table.Column<int>(type: "int", nullable: false),
                    SENDER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CONTENT = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SENT_AT = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IS_READ = table.Column<bool>(type: "bit", nullable: false),
                    READ_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ESCALATION_SENT_AT = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PLATFORM_MESSAGES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_PLATFORM_MESSAGES_PLATFORM_CONVERSATIONS_CONVERSATION_ID",
                        column: x => x.CONVERSATION_ID,
                        principalTable: "PLATFORM_CONVERSATIONS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SETUP_PROVIDER_LISTINGS",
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
                    SESSION_MINUTES = table.Column<int>(type: "int", nullable: false),
                    ESTIMATED_HOURS = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SETUP_PROVIDER_LISTINGS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_SETUP_PROVIDER_LISTINGS_SETUP_PROVIDER_MASTER_USER_ID",
                        column: x => x.USER_ID,
                        principalTable: "SETUP_PROVIDER_MASTER",
                        principalColumn: "USER_ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "INVENTORY_IMAGES",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PRODUCT_ID = table.Column<int>(type: "int", nullable: false),
                    IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    SORT_ORDER = table.Column<int>(type: "int", nullable: false),
                    CREATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INVENTORY_IMAGES", x => x.ID);
                    table.ForeignKey(
                        name: "FK_INVENTORY_IMAGES_VENDOR_PRODUCTS_PRODUCT_ID",
                        column: x => x.PRODUCT_ID,
                        principalTable: "VENDOR_PRODUCTS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "INVENTORY_TRANSACTIONS",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PRODUCT_ID = table.Column<int>(type: "int", nullable: false),
                    VENDOR_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TRANSACTION_TYPE = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PREVIOUS_QUANTITY = table.Column<int>(type: "int", nullable: false),
                    NEW_QUANTITY = table.Column<int>(type: "int", nullable: false),
                    QUANTITY_CHANGED = table.Column<int>(type: "int", nullable: false),
                    NOTES = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UNIT_VALUE = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    LINE_VALUE = table.Column<decimal>(type: "decimal(12,2)", nullable: true),
                    CREATED_AT = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_INVENTORY_TRANSACTIONS", x => x.ID);
                    table.ForeignKey(
                        name: "FK_INVENTORY_TRANSACTIONS_VENDOR_PRODUCTS_PRODUCT_ID",
                        column: x => x.PRODUCT_ID,
                        principalTable: "VENDOR_PRODUCTS",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_INVENTORY_IMAGES_PRODUCT_ID",
                table: "INVENTORY_IMAGES",
                column: "PRODUCT_ID");

            migrationBuilder.CreateIndex(
                name: "IX_INVENTORY_TRANSACTIONS_PRODUCT_ID",
                table: "INVENTORY_TRANSACTIONS",
                column: "PRODUCT_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ORDER_AUDIT_LOG_ORDER_ID",
                table: "ORDER_AUDIT_LOG",
                column: "ORDER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_ORDER_LINE_ITEMS_ORDER_ID",
                table: "ORDER_LINE_ITEMS",
                column: "ORDER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_PAYMENT_PROOF_MASTER_ORDER_ID",
                table: "PAYMENT_PROOF_MASTER",
                column: "ORDER_ID");

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_CONVERSATIONS_PARTICIPANT_A_ID_PARTICIPANT_B_ID",
                table: "PLATFORM_CONVERSATIONS",
                columns: new[] { "PARTICIPANT_A_ID", "PARTICIPANT_B_ID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PLATFORM_MESSAGES_CONVERSATION_ID",
                table: "PLATFORM_MESSAGES",
                column: "CONVERSATION_ID");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_PROVIDER_LISTINGS_USER_ID_IS_ACTIVE",
                table: "SETUP_PROVIDER_LISTINGS",
                columns: new[] { "USER_ID", "IS_ACTIVE" });

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_PROVIDER_MASTER_ROLE_NAME",
                table: "SETUP_PROVIDER_MASTER",
                column: "ROLE_NAME");

            migrationBuilder.CreateIndex(
                name: "IX_SETUP_PROVIDER_MASTER_ROLE_NAME_IS_ACTIVE_IS_SEARCHABLE",
                table: "SETUP_PROVIDER_MASTER",
                columns: new[] { "ROLE_NAME", "IS_ACTIVE", "IS_SEARCHABLE" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "INVENTORY_IMAGES");

            migrationBuilder.DropTable(
                name: "INVENTORY_TRANSACTIONS");

            migrationBuilder.DropTable(
                name: "ORDER_AUDIT_LOG");

            migrationBuilder.DropTable(
                name: "ORDER_LINE_ITEMS");

            migrationBuilder.DropTable(
                name: "PAYMENT_PROOF_MASTER");

            migrationBuilder.DropTable(
                name: "PLATFORM_MESSAGES");

            migrationBuilder.DropTable(
                name: "SETUP_PROVIDER_LISTINGS");

            migrationBuilder.DropTable(
                name: "VENDOR_PRODUCTS");

            migrationBuilder.DropTable(
                name: "ORDER_MASTER");

            migrationBuilder.DropTable(
                name: "PLATFORM_CONVERSATIONS");

            migrationBuilder.DropTable(
                name: "SETUP_PROVIDER_MASTER");

            migrationBuilder.DropColumn(
                name: "FeaturesJson",
                table: "PLATFORM_SERVICE_PRICING");

            migrationBuilder.DropColumn(
                name: "saved_asdraft",
                table: "PLATFORM_SERVICE_OFFERINGS");

            migrationBuilder.CreateTable(
                name: "SETUP_COURIOR_MASTER",
                columns: table => new
                {
                    USER_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    BASE_DELIVERY_FEE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    BUSINESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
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
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    STARTING_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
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
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DISPLAY_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    HOURLY_RATE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SESSION_DURATION_MIN = table.Column<int>(type: "int", nullable: false),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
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
                    AVERAGE_RATING = table.Column<decimal>(type: "decimal(3,2)", nullable: false),
                    BUSINESS_NAME = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CITY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    COUNTRY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    COVER_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    IS_SEARCHABLE = table.Column<bool>(type: "bit", nullable: false),
                    MIN_ORDER_VALUE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    MODIFIED_BY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    NTN_NUMBER = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    PRIMARY_CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PRIMARY_DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    PROFILE_IMAGE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PROFILE_SLUG = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    REVIEW_COUNT = table.Column<int>(type: "int", nullable: false),
                    SEARCH_KEYWORDS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TAGLINE = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFICATION_STATUS = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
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
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    COVERAGE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    COVERAGE_CITIES = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MAX_WEIGHT_KG = table.Column<decimal>(type: "decimal(10,2)", nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SAME_DAY_AVAILABLE = table.Column<bool>(type: "bit", nullable: false),
                    VEHICLE_TYPE = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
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
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ESTIMATED_HOURS = table.Column<int>(type: "int", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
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
                    CAMPAIGN_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    MARKETING_CHANNELS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PORTFOLIO_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TARGET_INDUSTRIES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    WEBSITE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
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
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DELIVERY_DAYS = table.Column<int>(type: "int", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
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
                    AVAILABILITY_NOTES = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EXPERTISE_AREAS = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    INDUSTRIES_SERVED = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LANGUAGES = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    LINKEDIN_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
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
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SESSION_MINUTES = table.Column<int>(type: "int", nullable: false),
                    SESSION_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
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
                    CNIC_DOCUMENT_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DELIVERY_AREAS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PORTFOLIO_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PRODUCT_TYPES = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RETURN_POLICY = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    VERIFIED_AT = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VERIFIED_BY_ADMIN_ID = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    WEBSITE_URL = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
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
                    BASE_PRICE = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    CATEGORY = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CREATED_DATE = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DELIVERY_DAYS = table.Column<int>(type: "int", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DOMAIN = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "bit", nullable: false),
                    MODIFIED_DATE = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PRICE_UNIT = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SEARCH_TAGS = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TITLE = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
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
    }
}
