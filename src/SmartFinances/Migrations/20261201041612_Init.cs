using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SmartFinances.Migrations
{
    /// <inheritdoc />
    public partial class Init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "noctua");

            migrationBuilder.EnsureSchema(
                name: "noctua_auth");

            migrationBuilder.CreateTable(
                name: "ChatMessages",
                schema: "noctua",
                columns: table => new
                {
                    Key = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SessionId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SerializedMessage = table.Column<string>(type: "text", nullable: true),
                    MessageText = table.Column<string>(type: "text", nullable: true),
                    EmittedTags = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatMessages", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "DetachedPlaidItems",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlaidItemId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AccessToken = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    InstitutionName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    DetachedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Environment = table.Column<string>(type: "text", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DetachedPlaidItems", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Merchants",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlaidEntityId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    LogoUrl = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    Website = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    PfcPrimary = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    PfcDetailed = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    PhoneNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Merchants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "noctua_auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sessions",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "text", nullable: true),
                    SerializedState = table.Column<string>(type: "text", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sessions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TrackedBudgets",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Category = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Month = table.Column<int>(type: "integer", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    LimitAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrackedBudgets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "noctua_auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Provider = table.Column<int>(type: "integer", nullable: false),
                    ProviderUserId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    FirstName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    LastName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    AvatarUrl = table.Column<string>(type: "text", nullable: true),
                    PhoneCountryCode = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    Country = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    City = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    HasLinkedAccount = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    HasSyncedTransactions = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    OnboardingCompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EnrichmentCache",
                schema: "noctua",
                columns: table => new
                {
                    DescriptorKey = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Vendor = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Environment = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    MerchantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Confidence = table.Column<int>(type: "integer", nullable: true),
                    NormalizerVersion = table.Column<int>(type: "integer", nullable: false),
                    ResolvedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SampleDescription = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnrichmentCache", x => new { x.DescriptorKey, x.Vendor, x.Environment });
                    table.CheckConstraint("CK_EnrichmentCache_Status_Merchant", "(\"Status\" = 'Resolved' AND \"MerchantId\" IS NOT NULL) OR (\"Status\" = 'Unresolved' AND \"MerchantId\" IS NULL)");
                    table.ForeignKey(
                        name: "FK_EnrichmentCache_Merchants_MerchantId",
                        column: x => x.MerchantId,
                        principalSchema: "noctua",
                        principalTable: "Merchants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Transactions",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PlaidTransactionId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Date = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    PlaidAccountId = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    MerchantId = table.Column<Guid>(type: "uuid", nullable: true),
                    Category = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    Pending = table.Column<bool>(type: "boolean", nullable: false),
                    AuthorizedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    PaymentChannel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Currency = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    DetailedCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    RawPrimaryCategory = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RawDetailedCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    LastEnrichedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Location_Address = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Location_City = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Location_Country = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Location_Lat = table.Column<double>(type: "double precision", nullable: true),
                    Location_Long = table.Column<double>(type: "double precision", nullable: true),
                    Location_PostalCode = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Location_Region = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Location_StoreNumber = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ConfidenceLevel = table.Column<int>(type: "integer", nullable: false),
                    PlaidDetailedCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PlaidPrimaryCategory = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Transactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Transactions_Merchants_MerchantId",
                        column: x => x.MerchantId,
                        principalSchema: "noctua",
                        principalTable: "Merchants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "role_claims",
                schema: "noctua_auth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_role_claims_roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "noctua_auth",
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlaidItems",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlaidItemId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    AccessToken = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Cursor = table.Column<string>(type: "text", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    InstitutionName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    InitialUpdateComplete = table.Column<bool>(type: "boolean", nullable: false),
                    HistoricalUpdateComplete = table.Column<bool>(type: "boolean", nullable: false),
                    LastWebhookReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Environment = table.Column<string>(type: "text", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaidItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlaidItems_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecurringTransactions",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Source = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    PlaidStreamId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    PlaidAccountId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Description = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    MerchantName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    FirstDate = table.Column<DateOnly>(type: "date", nullable: false),
                    LastDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PredictedNextDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Frequency = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AverageAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    AverageAmountCurrency = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    LastAmount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    LastAmountCurrency = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    IsPlaidActive = table.Column<bool>(type: "boolean", nullable: true),
                    Starred = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    UserNotes = table.Column<string>(type: "character varying(1024)", maxLength: 1024, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSyncedFromPlaidAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CategoryConfidenceLevel = table.Column<int>(type: "integer", nullable: false),
                    PlaidDetailedCategory = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PlaidPrimaryCategory = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurringTransactions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurringTransactions_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                schema: "noctua_auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Token = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ReplacedByToken = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    RevocationReason = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                schema: "noctua_auth",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_user_claims_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                schema: "noctua_auth",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_logins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_user_logins_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                schema: "noctua_auth",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_user_roles_roles_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "noctua_auth",
                        principalTable: "roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_user_roles_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                schema: "noctua_auth",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_tokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_user_tokens_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "noctua_auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlaidAccounts",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlaidItemFk = table.Column<int>(type: "integer", nullable: false),
                    PlaidAccountId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    OfficialName = table.Column<string>(type: "text", nullable: true),
                    Mask = table.Column<string>(type: "text", nullable: true),
                    Type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Subtype = table.Column<string>(type: "text", nullable: true),
                    CurrentBalance = table.Column<decimal>(type: "numeric", nullable: true),
                    AvailableBalance = table.Column<decimal>(type: "numeric", nullable: true),
                    Currency = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaidAccounts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlaidAccounts_PlaidItems_PlaidItemFk",
                        column: x => x.PlaidItemFk,
                        principalSchema: "noctua",
                        principalTable: "PlaidItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PlaidSyncRecords",
                schema: "noctua",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PlaidItemFk = table.Column<int>(type: "integer", nullable: false),
                    PlaidItemId = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    SyncedAt = table.Column<long>(type: "bigint", nullable: false),
                    FetchRangeStart = table.Column<DateOnly>(type: "date", nullable: true),
                    FetchRangeEnd = table.Column<DateOnly>(type: "date", nullable: true),
                    Added = table.Column<int>(type: "integer", nullable: false),
                    Modified = table.Column<int>(type: "integer", nullable: false),
                    Removed = table.Column<int>(type: "integer", nullable: false),
                    TotalFetched = table.Column<int>(type: "integer", nullable: false),
                    BatchCount = table.Column<int>(type: "integer", nullable: false),
                    Cursor = table.Column<string>(type: "text", nullable: true),
                    HasMore = table.Column<bool>(type: "boolean", nullable: false),
                    Trigger = table.Column<string>(type: "text", nullable: true),
                    DurationMs = table.Column<long>(type: "bigint", nullable: true),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlaidSyncRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PlaidSyncRecords_PlaidItems_PlaidItemFk",
                        column: x => x.PlaidItemFk,
                        principalSchema: "noctua",
                        principalTable: "PlaidItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatMessages_SessionId",
                schema: "noctua",
                table: "ChatMessages",
                column: "SessionId");

            migrationBuilder.CreateIndex(
                name: "IX_DetachedPlaidItems_PlaidItemId",
                schema: "noctua",
                table: "DetachedPlaidItems",
                column: "PlaidItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DetachedPlaidItems_UserId",
                schema: "noctua",
                table: "DetachedPlaidItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_EnrichmentCache_ExpiresAt",
                schema: "noctua",
                table: "EnrichmentCache",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_EnrichmentCache_MerchantId",
                schema: "noctua",
                table: "EnrichmentCache",
                column: "MerchantId");

            migrationBuilder.CreateIndex(
                name: "IX_Merchants_PlaidEntityId",
                schema: "noctua",
                table: "Merchants",
                column: "PlaidEntityId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlaidAccounts_PlaidAccountId",
                schema: "noctua",
                table: "PlaidAccounts",
                column: "PlaidAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaidAccounts_PlaidItemFk",
                schema: "noctua",
                table: "PlaidAccounts",
                column: "PlaidItemFk");

            migrationBuilder.CreateIndex(
                name: "IX_PlaidItems_PlaidItemId",
                schema: "noctua",
                table: "PlaidItems",
                column: "PlaidItemId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PlaidItems_UserId",
                schema: "noctua",
                table: "PlaidItems",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_PlaidSyncRecords_PlaidItemFk",
                schema: "noctua",
                table: "PlaidSyncRecords",
                column: "PlaidItemFk");

            migrationBuilder.CreateIndex(
                name: "IX_PlaidSyncRecords_PlaidItemId",
                schema: "noctua",
                table: "PlaidSyncRecords",
                column: "PlaidItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_PlaidStreamId",
                schema: "noctua",
                table: "RecurringTransactions",
                column: "PlaidStreamId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_UserId",
                schema: "noctua",
                table: "RecurringTransactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringTransactions_UserId_IsActive",
                schema: "noctua",
                table: "RecurringTransactions",
                columns: new[] { "UserId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_Token",
                schema: "noctua_auth",
                table: "refresh_tokens",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId",
                schema: "noctua_auth",
                table: "refresh_tokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_role_claims_RoleId",
                schema: "noctua_auth",
                table: "role_claims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "noctua_auth",
                table: "roles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sessions_UserId",
                schema: "noctua",
                table: "Sessions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TrackedBudgets_UserId_Month_Year",
                schema: "noctua",
                table: "TrackedBudgets",
                columns: new[] { "UserId", "Month", "Year" });

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_Date",
                schema: "noctua",
                table: "Transactions",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_MerchantId",
                schema: "noctua",
                table: "Transactions",
                column: "MerchantId");

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_PlaidTransactionId",
                schema: "noctua",
                table: "Transactions",
                column: "PlaidTransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_user_claims_UserId",
                schema: "noctua_auth",
                table: "user_claims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_user_logins_UserId",
                schema: "noctua_auth",
                table: "user_logins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_user_roles_RoleId",
                schema: "noctua_auth",
                table: "user_roles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "noctua_auth",
                table: "users",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "noctua_auth",
                table: "users",
                column: "NormalizedUserName",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChatMessages",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "DetachedPlaidItems",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "EnrichmentCache",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "PlaidAccounts",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "PlaidSyncRecords",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "RecurringTransactions",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "refresh_tokens",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "role_claims",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "Sessions",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "TrackedBudgets",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "Transactions",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "user_claims",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "user_logins",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "user_tokens",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "PlaidItems",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "Merchants",
                schema: "noctua");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "noctua_auth");

            migrationBuilder.DropTable(
                name: "users",
                schema: "noctua_auth");
        }
    }
}
