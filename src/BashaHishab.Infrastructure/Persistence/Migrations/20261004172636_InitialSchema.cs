using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BashaHishab.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class InitialSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "dbo");

        migrationBuilder.CreateTable(
            name: "AspNetUsers",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                PrimaryRole = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                ApprovalStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, collation: "Latin1_General_100_CI_AS"),
                EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                PhoneNumber = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                AccessFailedCount = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                table.CheckConstraint("CK_AspNetUsers_Approval", "[ApprovalStatus] IN ('PendingApproval','Approved')");
                table.CheckConstraint("CK_AspNetUsers_Role", "[PrimaryRole] IN ('admin','landlord','tenant')");
            });

        migrationBuilder.CreateTable(
            name: "account_lifecycle_history",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                AccountUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Source = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                OperatorIdentifier = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                PreviousRole = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewRole = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                PreviousApproval = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewApproval = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                PreviousEnabled = table.Column<bool>(type: "bit", nullable: true),
                NewEnabled = table.Column<bool>(type: "bit", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_account_lifecycle_history", x => x.Id);
                table.CheckConstraint("CK_account_lifecycle_history_Actor", "([EventType] IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NULL AND [OperatorIdentifier] IS NOT NULL AND LEN(LTRIM(RTRIM([OperatorIdentifier]))) > 0 AND LEN(LTRIM(RTRIM([Source]))) > 0) OR ([EventType] NOT IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NOT NULL)");
                table.CheckConstraint("CK_account_lifecycle_history_Approval", "([PreviousApproval] IS NULL OR [PreviousApproval] IN ('PendingApproval','Approved')) AND ([NewApproval] IS NULL OR [NewApproval] IN ('PendingApproval','Approved'))");
                table.CheckConstraint("CK_account_lifecycle_history_Approved", "[EventType] NOT IN ('Approved','BootstrapApproved') OR ([NewApproval] IS NOT NULL AND [NewApproval] = 'Approved' AND [NewRole] IS NOT NULL)");
                table.CheckConstraint("CK_account_lifecycle_history_Enable", "[EventType] NOT IN ('Enabled','Disabled') OR ([PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([EventType] = 'Enabled' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1) OR ([EventType] = 'Disabled' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0)))");
                table.CheckConstraint("CK_account_lifecycle_history_Event", "[EventType] IN ('Registered','CreatedByLandlord','DemoCreated','RoleAssigned','Approved','RoleChanged','Enabled','Disabled','BootstrapCreated','BootstrapApproved')");
                table.CheckConstraint("CK_account_lifecycle_history_Reason", "[EventType] NOT IN ('RoleChanged','Enabled','Disabled') OR ([Reason] IS NOT NULL AND LEN(LTRIM(RTRIM([Reason]))) > 0)");
                table.CheckConstraint("CK_account_lifecycle_history_Role", "([PreviousRole] IS NULL OR [PreviousRole] IN ('admin','landlord','tenant')) AND ([NewRole] IS NULL OR [NewRole] IN ('admin','landlord','tenant'))");
                table.CheckConstraint("CK_account_lifecycle_history_RoleChange", "[EventType] <> 'RoleChanged' OR ([PreviousRole] IS NOT NULL AND [NewRole] IS NOT NULL AND [PreviousRole] IN ('landlord','tenant') AND [NewRole] IN ('landlord','tenant') AND [PreviousRole] <> [NewRole] AND [NewApproval] IS NOT NULL AND [NewApproval] = 'Approved')");
                table.ForeignKey(
                    name: "FK_account_lifecycle_history_AspNetUsers_AccountUserId",
                    column: x => x.AccountUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_account_lifecycle_history_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserClaims",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserLogins",
            schema: "dbo",
            columns: table => new
            {
                LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                ProviderKey = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                table.ForeignKey(
                    name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "AspNetUserTokens",
            schema: "dbo",
            columns: table => new
            {
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                LoginProvider = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name })
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "properties",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                LandlordId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Address = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                Area = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_CI_AS"),
                CityTown = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false, collation: "Latin1_General_100_CI_AS"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_properties", x => x.Id);
                table.CheckConstraint("CK_properties_Location", "LEN(LTRIM(RTRIM([Area]))) > 0 AND LEN(LTRIM(RTRIM([CityTown]))) > 0");
                table.ForeignKey(
                    name: "FK_properties_AspNetUsers_LandlordId",
                    column: x => x.LandlordId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "units",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PropertyId = table.Column<long>(type: "bigint", nullable: false),
                UnitLabel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                DefaultRent = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                PropertyType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true, collation: "Latin1_General_100_CI_AS"),
                Bedrooms = table.Column<int>(type: "int", nullable: false),
                Bathrooms = table.Column<int>(type: "int", nullable: false),
                Size = table.Column<int>(type: "int", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_units", x => x.Id);
                table.CheckConstraint("CK_units_Bathrooms", "[Bathrooms] >= 1");
                table.CheckConstraint("CK_units_Bedrooms", "[Bedrooms] >= 1");
                table.CheckConstraint("CK_units_Rent", "[DefaultRent] >= 0");
                table.CheckConstraint("CK_units_Size", "[Size] IS NULL OR [Size] > 0");
                table.ForeignKey(
                    name: "FK_units_properties_PropertyId",
                    column: x => x.PropertyId,
                    principalSchema: "dbo",
                    principalTable: "properties",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "rental_listings",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UnitId = table.Column<long>(type: "bigint", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                AdvertisedRent = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Draft"),
                AvailabilityStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Available"),
                AvailableFrom = table.Column<DateOnly>(type: "date", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                PublishedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_rental_listings", x => x.Id);
                table.CheckConstraint("CK_rental_listings_Availability", "[AvailabilityStatus] IN ('Available','Not Available') AND ([AvailabilityStatus] <> 'Available' OR [AvailableFrom] IS NOT NULL)");
                table.CheckConstraint("CK_rental_listings_Rent", "[AdvertisedRent] > 0");
                table.CheckConstraint("CK_rental_listings_Status", "[Status] IN ('Draft','Published','Paused','Closed','Hidden')");
                table.ForeignKey(
                    name: "FK_rental_listings_units_UnitId",
                    column: x => x.UnitId,
                    principalSchema: "dbo",
                    principalTable: "units",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "tenancies",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UnitId = table.Column<long>(type: "bigint", nullable: false),
                TenantId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true),
                AgreedRent = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                BillingDay = table.Column<byte>(type: "tinyint", nullable: false),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                ClosedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tenancies", x => x.Id);
                table.CheckConstraint("CK_tenancies_BillingDay", "[BillingDay] BETWEEN 1 AND 28");
                table.CheckConstraint("CK_tenancies_Closure", "([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] <> 'Closed' AND [ClosedAt] IS NULL)");
                table.CheckConstraint("CK_tenancies_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                table.CheckConstraint("CK_tenancies_Rent", "[AgreedRent] > 0");
                table.CheckConstraint("CK_tenancies_Status", "[Status] IN ('Pending','Active','Closed')");
                table.ForeignKey(
                    name: "FK_tenancies_AspNetUsers_TenantId",
                    column: x => x.TenantId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancies_units_UnitId",
                    column: x => x.UnitId,
                    principalSchema: "dbo",
                    principalTable: "units",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "listing_activity",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                ListingId = table.Column<long>(type: "bigint", nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_listing_activity", x => x.Id);
                table.CheckConstraint("CK_listing_activity_Event", "[EventType] IN ('Created','Published','Paused','Closed')");
                table.CheckConstraint("CK_listing_activity_Shape", "([EventType] = 'Created' AND [PreviousStatus] IS NULL) OR ([EventType] = 'Published' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Published') OR ([EventType] = 'Paused' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Paused') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Closed')");
                table.CheckConstraint("CK_listing_activity_States", "[NewStatus] IS NOT NULL AND [NewStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden'))");
                table.ForeignKey(
                    name: "FK_listing_activity_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_listing_activity_rental_listings_ListingId",
                    column: x => x.ListingId,
                    principalSchema: "dbo",
                    principalTable: "rental_listings",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "listing_audiences",
            schema: "dbo",
            columns: table => new
            {
                ListingId = table.Column<long>(type: "bigint", nullable: false),
                Audience = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_listing_audiences", x => new { x.ListingId, x.Audience });
                table.CheckConstraint("CK_listing_audiences_Audience", "[Audience] IN ('Bachelor','Sub-let','Small Family','Large Family')");
                table.ForeignKey(
                    name: "FK_listing_audiences_rental_listings_ListingId",
                    column: x => x.ListingId,
                    principalSchema: "dbo",
                    principalTable: "rental_listings",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "listing_images",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ListingId = table.Column<long>(type: "bigint", nullable: false),
                StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false, collation: "Latin1_General_100_BIN2"),
                FileFormat = table.Column<string>(type: "varchar(4)", maxLength: 4, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                DisplayOrder = table.Column<byte>(type: "tinyint", nullable: false),
                Caption = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_listing_images", x => x.Id);
                table.CheckConstraint("CK_listing_images_Caption", "[Caption] IS NULL OR LEN(LTRIM(RTRIM([Caption]))) > 0");
                table.CheckConstraint("CK_listing_images_Format", "[FileFormat] IN ('JPEG','PNG')");
                table.CheckConstraint("CK_listing_images_Order", "[DisplayOrder] BETWEEN 1 AND 4");
                table.CheckConstraint("CK_listing_images_Size", "[FileSizeBytes] > 0 AND [FileSizeBytes] <= 4194304");
                table.ForeignKey(
                    name: "FK_listing_images_rental_listings_ListingId",
                    column: x => x.ListingId,
                    principalSchema: "dbo",
                    principalTable: "rental_listings",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "listing_inquiries",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ListingId = table.Column<long>(type: "bigint", nullable: false),
                TenantUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Open"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                ClosedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_listing_inquiries", x => x.Id);
                table.CheckConstraint("CK_listing_inquiries_Closure", "([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] = 'Open' AND [ClosedAt] IS NULL)");
                table.CheckConstraint("CK_listing_inquiries_Status", "[Status] IN ('Open','Closed')");
                table.ForeignKey(
                    name: "FK_listing_inquiries_AspNetUsers_TenantUserId",
                    column: x => x.TenantUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_listing_inquiries_rental_listings_ListingId",
                    column: x => x.ListingId,
                    principalSchema: "dbo",
                    principalTable: "rental_listings",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "moderation_history",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ListingId = table.Column<long>(type: "bigint", nullable: true),
                AccountUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                ModeratorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Action = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                PreviousEnabled = table.Column<bool>(type: "bit", nullable: true),
                NewEnabled = table.Column<bool>(type: "bit", nullable: true),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_moderation_history", x => x.Id);
                table.CheckConstraint("CK_moderation_history_Reason", "LEN(LTRIM(RTRIM([Reason]))) > 0");
                table.CheckConstraint("CK_moderation_history_Shape", "([ListingId] IS NOT NULL AND [AccountUserId] IS NULL AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND [NewStatus] IS NOT NULL AND [PreviousEnabled] IS NULL AND [NewEnabled] IS NULL AND (([Action] = 'Hide' AND [NewStatus] = 'Hidden') OR ([Action] = 'Restore' AND [PreviousStatus] = 'Hidden' AND [NewStatus] = 'Paused'))) OR ([ListingId] IS NULL AND [AccountUserId] IS NOT NULL AND [PreviousStatus] IS NULL AND [NewStatus] IS NULL AND [PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([Action] = 'Disable' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0) OR ([Action] = 'Enable' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1)))");
                table.ForeignKey(
                    name: "FK_moderation_history_AspNetUsers_AccountUserId",
                    column: x => x.AccountUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_moderation_history_AspNetUsers_ModeratorUserId",
                    column: x => x.ModeratorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_moderation_history_rental_listings_ListingId",
                    column: x => x.ListingId,
                    principalSchema: "dbo",
                    principalTable: "rental_listings",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "bills",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                BillingMonth = table.Column<DateOnly>(type: "date", nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bills", x => x.Id);
                table.CheckConstraint("CK_bills_Month", "DAY([BillingMonth]) = 1");
                table.ForeignKey(
                    name: "FK_bills_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "deposit_ledger",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                EntryType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Note = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                RecordedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_deposit_ledger", x => x.Id);
                table.CheckConstraint("CK_deposit_ledger_Amount", "[Amount] > 0");
                table.CheckConstraint("CK_deposit_ledger_Type", "[EntryType] IN ('received','refunded')");
                table.ForeignKey(
                    name: "FK_deposit_ledger_AspNetUsers_RecordedByUserId",
                    column: x => x.RecordedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_deposit_ledger_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "maintenance_requests",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                OpenedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Category = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "open"),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_maintenance_requests", x => x.Id);
                table.CheckConstraint("CK_maintenance_requests_Category", "[Category] IN ('plumbing','electricity','structure','other')");
                table.CheckConstraint("CK_maintenance_requests_Status", "[Status] IN ('open','in_progress','resolved')");
                table.ForeignKey(
                    name: "FK_maintenance_requests_AspNetUsers_OpenedByUserId",
                    column: x => x.OpenedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_maintenance_requests_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "inquiry_activity",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                InquiryId = table.Column<long>(type: "bigint", nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_inquiry_activity", x => x.Id);
                table.CheckConstraint("CK_inquiry_activity_Event", "[EventType] IN ('Created','Closed','Reopened')");
                table.CheckConstraint("CK_inquiry_activity_Shape", "[NewStatus] IS NOT NULL AND (([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] = 'Open') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Open' AND [NewStatus] = 'Closed') OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] = 'Open'))");
                table.ForeignKey(
                    name: "FK_inquiry_activity_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_inquiry_activity_listing_inquiries_InquiryId",
                    column: x => x.InquiryId,
                    principalSchema: "dbo",
                    principalTable: "listing_inquiries",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "inquiry_messages",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                InquiryId = table.Column<long>(type: "bigint", nullable: false),
                SenderUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Body = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                SentAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_inquiry_messages", x => x.Id);
                table.CheckConstraint("CK_inquiry_messages_Body", "LEN(LTRIM(RTRIM([Body]))) > 0");
                table.ForeignKey(
                    name: "FK_inquiry_messages_AspNetUsers_SenderUserId",
                    column: x => x.SenderUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_inquiry_messages_listing_inquiries_InquiryId",
                    column: x => x.InquiryId,
                    principalSchema: "dbo",
                    principalTable: "listing_inquiries",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "bill_items",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BillId = table.Column<long>(type: "bigint", nullable: false),
                ChargeType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Description = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bill_items", x => x.Id);
                table.CheckConstraint("CK_bill_items_Amount", "[Amount] >= 0");
                table.CheckConstraint("CK_bill_items_Type", "[ChargeType] IN ('rent','electricity','water','service','other')");
                table.ForeignKey(
                    name: "FK_bill_items_bills_BillId",
                    column: x => x.BillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "payment_submissions",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                TargetBillId = table.Column<long>(type: "bigint", nullable: false),
                SubmittedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                Method = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                ReferenceNote = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "submitted"),
                ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                ReviewedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                ConfirmationNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RejectionReason = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_payment_submissions", x => x.Id);
                table.CheckConstraint("CK_payment_submissions_Amount", "[Amount] > 0");
                table.CheckConstraint("CK_payment_submissions_Method", "[Method] IN ('cash','bank','bkash','nagad','other')");
                table.CheckConstraint("CK_payment_submissions_Review", "([Status] = 'submitted' AND [ReviewedByUserId] IS NULL AND [ReviewedAt] IS NULL AND [ConfirmationNote] IS NULL AND [RejectionReason] IS NULL) OR ([Status] = 'confirmed' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ConfirmationNote] IS NOT NULL AND LEN(LTRIM(RTRIM([ConfirmationNote]))) > 0 AND [RejectionReason] IS NULL) OR ([Status] = 'rejected' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [RejectionReason] IS NOT NULL AND LEN(LTRIM(RTRIM([RejectionReason]))) > 0 AND [ConfirmationNote] IS NULL)");
                table.CheckConstraint("CK_payment_submissions_Reviewer", "[ReviewedByUserId] IS NULL OR [ReviewedByUserId] <> [SubmittedByUserId]");
                table.ForeignKey(
                    name: "FK_payment_submissions_AspNetUsers_ReviewedByUserId",
                    column: x => x.ReviewedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_payment_submissions_AspNetUsers_SubmittedByUserId",
                    column: x => x.SubmittedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_payment_submissions_bills_TargetBillId",
                    column: x => x.TargetBillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_payment_submissions_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "prepaid_ledger",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                BillId = table.Column<long>(type: "bigint", nullable: true),
                EntryType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Note = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                RecordedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_prepaid_ledger", x => x.Id);
                table.CheckConstraint("CK_prepaid_ledger_Amount", "[Amount] > 0");
                table.CheckConstraint("CK_prepaid_ledger_Bill", "[EntryType] <> 'applied' OR [BillId] IS NOT NULL");
                table.CheckConstraint("CK_prepaid_ledger_Type", "[EntryType] IN ('received','applied','refunded')");
                table.ForeignKey(
                    name: "FK_prepaid_ledger_AspNetUsers_RecordedByUserId",
                    column: x => x.RecordedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_prepaid_ledger_bills_BillId",
                    column: x => x.BillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_prepaid_ledger_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "tenancy_agreements",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                Kind = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                AgreementText = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                InitiatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                LandlordPartyId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                TenantPartyId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                BillId = table.Column<long>(type: "bigint", nullable: true),
                PreviousDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                ProposedDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                ExpectedTenancyStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                AppliedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tenancy_agreements", x => x.Id);
                table.CheckConstraint("CK_tenancy_agreements_Parties", "[LandlordPartyId] <> [TenantPartyId]");
                table.CheckConstraint("CK_tenancy_agreements_Shape", "([Kind] = 'DueDateChange' AND [BillId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [ProposedDueDate] IS NOT NULL AND [ExpectedTenancyStatus] IS NULL) OR ([Kind] = 'Reopen' AND [BillId] IS NULL AND [PreviousDueDate] IS NULL AND [ProposedDueDate] IS NULL AND [ExpectedTenancyStatus] IS NOT NULL AND [ExpectedTenancyStatus] = 'Closed')");
                table.CheckConstraint("CK_tenancy_agreements_Text", "LEN(LTRIM(RTRIM([AgreementText]))) > 0");
                table.ForeignKey(
                    name: "FK_tenancy_agreements_AspNetUsers_InitiatedByUserId",
                    column: x => x.InitiatedByUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_agreements_AspNetUsers_LandlordPartyId",
                    column: x => x.LandlordPartyId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_agreements_AspNetUsers_TenantPartyId",
                    column: x => x.TenantPartyId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_agreements_bills_BillId",
                    column: x => x.BillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_agreements_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "maintenance_updates",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RequestId = table.Column<long>(type: "bigint", nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                FromStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                ToStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                Note = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_maintenance_updates", x => x.Id);
                table.CheckConstraint("CK_maintenance_updates_Opening", "[FromStatus] IS NOT NULL OR [ToStatus] = 'open'");
                table.CheckConstraint("CK_maintenance_updates_Status", "[ToStatus] IN ('open','in_progress','resolved') AND ([FromStatus] IS NULL OR [FromStatus] IN ('open','in_progress','resolved'))");
                table.ForeignKey(
                    name: "FK_maintenance_updates_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_maintenance_updates_maintenance_requests_RequestId",
                    column: x => x.RequestId,
                    principalSchema: "dbo",
                    principalTable: "maintenance_requests",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "payment_allocations",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PaymentId = table.Column<long>(type: "bigint", nullable: false),
                BillId = table.Column<long>(type: "bigint", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_payment_allocations", x => x.Id);
                table.CheckConstraint("CK_payment_allocations_Amount", "[Amount] > 0");
                table.ForeignKey(
                    name: "FK_payment_allocations_bills_BillId",
                    column: x => x.BillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_payment_allocations_payment_submissions_PaymentId",
                    column: x => x.PaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "receipts",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                PaymentId = table.Column<long>(type: "bigint", nullable: false),
                ReceiptNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false, computedColumnSql: "CONVERT(nvarchar(32), N'RCP-' + CONVERT(nvarchar(20), [Id]))", stored: true),
                IssuedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                ConfirmedAmount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                Currency = table.Column<string>(type: "char(3)", maxLength: 3, nullable: false),
                PaymentMethod = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                TenantNameSnapshot = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                LandlordNameSnapshot = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                PropertyNameSnapshot = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                UnitLabelSnapshot = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                BillDescriptionSnapshot = table.Column<string>(type: "nvarchar(max)", nullable: false),
                BillingMonthSnapshot = table.Column<DateOnly>(type: "date", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_receipts", x => x.Id);
                table.CheckConstraint("CK_receipts_Amount", "[ConfirmedAmount] > 0");
                table.CheckConstraint("CK_receipts_Currency", "[Currency] = 'BDT'");
                table.CheckConstraint("CK_receipts_Method", "[PaymentMethod] IN ('cash','bank','bkash','nagad','other')");
                table.CheckConstraint("CK_receipts_Month", "DAY([BillingMonthSnapshot]) = 1");
                table.ForeignKey(
                    name: "FK_receipts_payment_submissions_PaymentId",
                    column: x => x.PaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "financial_command_results",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Operation = table.Column<string>(type: "varchar(48)", maxLength: 48, nullable: false),
                IdempotencyKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                RequestPaymentId = table.Column<long>(type: "bigint", nullable: true),
                RequestBillId = table.Column<long>(type: "bigint", nullable: true),
                RequestFingerprint = table.Column<byte[]>(type: "binary(32)", maxLength: 32, nullable: false),
                ProcessingStatus = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                ProcessedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: true),
                ResultPaymentId = table.Column<long>(type: "bigint", nullable: true),
                ResultPrepaidEntryId = table.Column<long>(type: "bigint", nullable: true),
                ResultDepositEntryId = table.Column<long>(type: "bigint", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_financial_command_results", x => x.Id);
                table.CheckConstraint("CK_financial_command_results_Operation", "[Operation] IN ('ConfirmPayment','RejectPayment','ReceivePrepaid','ApplyPrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit')");
                table.CheckConstraint("CK_financial_command_results_Request", "([Operation] IN ('ConfirmPayment','RejectPayment') AND [RequestPaymentId] IS NOT NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] = 'ApplyPrepaid' AND [RequestPaymentId] IS NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] IN ('ReceivePrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit') AND [RequestPaymentId] IS NULL AND ([Operation] IN ('ReceivePrepaid','RefundPrepaid') OR [RequestBillId] IS NULL))");
                table.CheckConstraint("CK_financial_command_results_State", "([ProcessingStatus] = 'Processing' AND [ProcessedAt] IS NULL AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([ProcessingStatus] = 'Succeeded' AND [ProcessedAt] IS NOT NULL AND (([Operation] IN ('ConfirmPayment','RejectPayment') AND [ResultPaymentId] IS NOT NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceivePrepaid','ApplyPrepaid','RefundPrepaid') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NOT NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceiveDeposit','RefundDeposit') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NOT NULL)))");
                table.ForeignKey(
                    name: "FK_financial_command_results_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_bills_RequestBillId",
                    column: x => x.RequestBillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_deposit_ledger_ResultDepositEntryId",
                    column: x => x.ResultDepositEntryId,
                    principalSchema: "dbo",
                    principalTable: "deposit_ledger",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_payment_submissions_RequestPaymentId",
                    column: x => x.RequestPaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_payment_submissions_ResultPaymentId",
                    column: x => x.ResultPaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_prepaid_ledger_ResultPrepaidEntryId",
                    column: x => x.ResultPrepaidEntryId,
                    principalSchema: "dbo",
                    principalTable: "prepaid_ledger",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_command_results_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "agreement_acceptances",
            schema: "dbo",
            columns: table => new
            {
                AgreementId = table.Column<long>(type: "bigint", nullable: false),
                ParticipantUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                AcceptedAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_agreement_acceptances", x => new { x.AgreementId, x.ParticipantUserId })
                    .Annotation("SqlServer:Clustered", false);
                table.ForeignKey(
                    name: "FK_agreement_acceptances_AspNetUsers_ParticipantUserId",
                    column: x => x.ParticipantUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_agreement_acceptances_tenancy_agreements_AgreementId",
                    column: x => x.AgreementId,
                    principalSchema: "dbo",
                    principalTable: "tenancy_agreements",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "tenancy_activity",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                TenancyId = table.Column<long>(type: "bigint", nullable: false),
                PreviousStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                NewStatus = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: true),
                AgreementId = table.Column<long>(type: "bigint", nullable: true),
                StartDate = table.Column<DateOnly>(type: "date", nullable: true),
                EndDate = table.Column<DateOnly>(type: "date", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_tenancy_activity", x => x.Id);
                table.CheckConstraint("CK_tenancy_activity_Event", "[EventType] IN ('Created','Activated','Closed','PendingCancelled','Reopened')");
                table.CheckConstraint("CK_tenancy_activity_Shape", "([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NULL) OR ([EventType] = 'Activated' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Active' AND [AgreementId] IS NULL) OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Active' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'PendingCancelled' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NOT NULL)");
                table.CheckConstraint("CK_tenancy_activity_States", "[NewStatus] IS NOT NULL AND [NewStatus] IN ('Pending','Active','Closed') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Pending','Active','Closed'))");
                table.ForeignKey(
                    name: "FK_tenancy_activity_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_activity_tenancies_TenancyId",
                    column: x => x.TenancyId,
                    principalSchema: "dbo",
                    principalTable: "tenancies",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_tenancy_activity_tenancy_agreements_AgreementId",
                    column: x => x.AgreementId,
                    principalSchema: "dbo",
                    principalTable: "tenancy_agreements",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "bill_activity",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                BillId = table.Column<long>(type: "bigint", nullable: false),
                PaymentId = table.Column<long>(type: "bigint", nullable: true),
                AllocationId = table.Column<long>(type: "bigint", nullable: true),
                PrepaidEntryId = table.Column<long>(type: "bigint", nullable: true),
                AgreementId = table.Column<long>(type: "bigint", nullable: true),
                PreviousDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                NewDueDate = table.Column<DateOnly>(type: "date", nullable: true),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_bill_activity", x => x.Id);
                table.CheckConstraint("CK_bill_activity_Amount", "[Amount] IS NULL OR [Amount] >= 0");
                table.CheckConstraint("CK_bill_activity_Dates", "[EventType] = 'DueDateChanged' OR ([PreviousDueDate] IS NULL AND [NewDueDate] IS NULL)");
                table.CheckConstraint("CK_bill_activity_Event", "[EventType] IN ('Created','PaymentConfirmed','PaymentRejected','PaymentAllocated','PrepaidApplied','DueDateChanged')");
                table.CheckConstraint("CK_bill_activity_Shape", "([EventType] = 'Created' AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] IN ('PaymentConfirmed','PaymentRejected') AND [PaymentId] IS NOT NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PaymentAllocated' AND [AllocationId] IS NOT NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PrepaidApplied' AND [PrepaidEntryId] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'DueDateChanged' AND [AgreementId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [NewDueDate] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL)");
                table.ForeignKey(
                    name: "FK_bill_activity_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_bill_activity_bills_BillId",
                    column: x => x.BillId,
                    principalSchema: "dbo",
                    principalTable: "bills",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_bill_activity_payment_allocations_AllocationId",
                    column: x => x.AllocationId,
                    principalSchema: "dbo",
                    principalTable: "payment_allocations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_bill_activity_payment_submissions_PaymentId",
                    column: x => x.PaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_bill_activity_prepaid_ledger_PrepaidEntryId",
                    column: x => x.PrepaidEntryId,
                    principalSchema: "dbo",
                    principalTable: "prepaid_ledger",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_bill_activity_tenancy_agreements_AgreementId",
                    column: x => x.AgreementId,
                    principalSchema: "dbo",
                    principalTable: "tenancy_agreements",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateTable(
            name: "financial_activity",
            schema: "dbo",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                EventType = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2(7)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                PaymentId = table.Column<long>(type: "bigint", nullable: true),
                AllocationId = table.Column<long>(type: "bigint", nullable: true),
                PrepaidEntryId = table.Column<long>(type: "bigint", nullable: true),
                DepositEntryId = table.Column<long>(type: "bigint", nullable: true),
                Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_financial_activity", x => x.Id);
                table.CheckConstraint("CK_financial_activity_Amount", "[Amount] IS NULL OR [Amount] > 0");
                table.CheckConstraint("CK_financial_activity_Event", "[EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected','AllocationCreated','PrepaidReceived','PrepaidApplied','PrepaidRefunded','DepositReceived','DepositRefunded')");
                table.CheckConstraint("CK_financial_activity_Shape", "([EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected') AND [PaymentId] IS NOT NULL) OR ([EventType] = 'AllocationCreated' AND [AllocationId] IS NOT NULL) OR ([EventType] IN ('PrepaidReceived','PrepaidApplied','PrepaidRefunded') AND [PrepaidEntryId] IS NOT NULL) OR ([EventType] IN ('DepositReceived','DepositRefunded') AND [DepositEntryId] IS NOT NULL)");
                table.CheckConstraint("CK_financial_activity_Source", "(CASE WHEN [PaymentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [AllocationId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PrepaidEntryId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DepositEntryId] IS NULL THEN 0 ELSE 1 END) = 1");
                table.ForeignKey(
                    name: "FK_financial_activity_AspNetUsers_ActorUserId",
                    column: x => x.ActorUserId,
                    principalSchema: "dbo",
                    principalTable: "AspNetUsers",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_activity_deposit_ledger_DepositEntryId",
                    column: x => x.DepositEntryId,
                    principalSchema: "dbo",
                    principalTable: "deposit_ledger",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_activity_payment_allocations_AllocationId",
                    column: x => x.AllocationId,
                    principalSchema: "dbo",
                    principalTable: "payment_allocations",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_activity_payment_submissions_PaymentId",
                    column: x => x.PaymentId,
                    principalSchema: "dbo",
                    principalTable: "payment_submissions",
                    principalColumn: "Id");
                table.ForeignKey(
                    name: "FK_financial_activity_prepaid_ledger_PrepaidEntryId",
                    column: x => x.PrepaidEntryId,
                    principalSchema: "dbo",
                    principalTable: "prepaid_ledger",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_account_lifecycle_history_AccountUserId_OccurredAt_Id",
            schema: "dbo",
            table: "account_lifecycle_history",
            columns: new[] { "AccountUserId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_account_lifecycle_history_ActorUserId",
            schema: "dbo",
            table: "account_lifecycle_history",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_agreement_acceptances_ParticipantUserId",
            schema: "dbo",
            table: "agreement_acceptances",
            column: "ParticipantUserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserClaims_UserId",
            schema: "dbo",
            table: "AspNetUserClaims",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUserLogins_UserId",
            schema: "dbo",
            table: "AspNetUserLogins",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "EmailIndex",
            schema: "dbo",
            table: "AspNetUsers",
            column: "NormalizedEmail",
            unique: true,
            filter: "[NormalizedEmail] IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_PhoneNumber",
            schema: "dbo",
            table: "AspNetUsers",
            column: "PhoneNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_AspNetUsers_PrimaryRole_ApprovalStatus_IsEnabled_Id",
            schema: "dbo",
            table: "AspNetUsers",
            columns: new[] { "PrimaryRole", "ApprovalStatus", "IsEnabled", "Id" });

        migrationBuilder.CreateIndex(
            name: "UserNameIndex",
            schema: "dbo",
            table: "AspNetUsers",
            column: "NormalizedUserName",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_ActorUserId",
            schema: "dbo",
            table: "bill_activity",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_AgreementId",
            schema: "dbo",
            table: "bill_activity",
            column: "AgreementId");

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_AllocationId",
            schema: "dbo",
            table: "bill_activity",
            column: "AllocationId");

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_BillId_OccurredAt_Id",
            schema: "dbo",
            table: "bill_activity",
            columns: new[] { "BillId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_PaymentId",
            schema: "dbo",
            table: "bill_activity",
            column: "PaymentId");

        migrationBuilder.CreateIndex(
            name: "IX_bill_activity_PrepaidEntryId",
            schema: "dbo",
            table: "bill_activity",
            column: "PrepaidEntryId");

        migrationBuilder.CreateIndex(
            name: "IX_bill_items_BillId",
            schema: "dbo",
            table: "bill_items",
            column: "BillId");

        migrationBuilder.CreateIndex(
            name: "IX_bills_DueDate_TenancyId_Id",
            schema: "dbo",
            table: "bills",
            columns: new[] { "DueDate", "TenancyId", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_bills_TenancyId_BillingMonth",
            schema: "dbo",
            table: "bills",
            columns: new[] { "TenancyId", "BillingMonth" },
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_deposit_ledger_RecordedByUserId",
            schema: "dbo",
            table: "deposit_ledger",
            column: "RecordedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_deposit_ledger_TenancyId_RecordedAt_Id",
            schema: "dbo",
            table: "deposit_ledger",
            columns: new[] { "TenancyId", "RecordedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_financial_activity_ActorUserId",
            schema: "dbo",
            table: "financial_activity",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_activity_AllocationId_OccurredAt_Id",
            schema: "dbo",
            table: "financial_activity",
            columns: new[] { "AllocationId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_financial_activity_DepositEntryId_OccurredAt_Id",
            schema: "dbo",
            table: "financial_activity",
            columns: new[] { "DepositEntryId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_financial_activity_PaymentId_OccurredAt_Id",
            schema: "dbo",
            table: "financial_activity",
            columns: new[] { "PaymentId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_financial_activity_PrepaidEntryId_OccurredAt_Id",
            schema: "dbo",
            table: "financial_activity",
            columns: new[] { "PrepaidEntryId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_ActorUserId_Operation_IdempotencyKey",
            schema: "dbo",
            table: "financial_command_results",
            columns: new[] { "ActorUserId", "Operation", "IdempotencyKey" },
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_RequestBillId",
            schema: "dbo",
            table: "financial_command_results",
            column: "RequestBillId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_RequestPaymentId",
            schema: "dbo",
            table: "financial_command_results",
            column: "RequestPaymentId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_ResultDepositEntryId",
            schema: "dbo",
            table: "financial_command_results",
            column: "ResultDepositEntryId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_ResultPaymentId",
            schema: "dbo",
            table: "financial_command_results",
            column: "ResultPaymentId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_ResultPrepaidEntryId",
            schema: "dbo",
            table: "financial_command_results",
            column: "ResultPrepaidEntryId");

        migrationBuilder.CreateIndex(
            name: "IX_financial_command_results_TenancyId",
            schema: "dbo",
            table: "financial_command_results",
            column: "TenancyId");

        migrationBuilder.CreateIndex(
            name: "IX_inquiry_activity_ActorUserId",
            schema: "dbo",
            table: "inquiry_activity",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_inquiry_activity_InquiryId_OccurredAt_Id",
            schema: "dbo",
            table: "inquiry_activity",
            columns: new[] { "InquiryId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_inquiry_messages_InquiryId_SentAt_Id",
            schema: "dbo",
            table: "inquiry_messages",
            columns: new[] { "InquiryId", "SentAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_inquiry_messages_SenderUserId",
            schema: "dbo",
            table: "inquiry_messages",
            column: "SenderUserId");

        migrationBuilder.CreateIndex(
            name: "IX_listing_activity_ActorUserId",
            schema: "dbo",
            table: "listing_activity",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_listing_activity_ListingId_OccurredAt_Id",
            schema: "dbo",
            table: "listing_activity",
            columns: new[] { "ListingId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_listing_audiences_Audience_ListingId",
            schema: "dbo",
            table: "listing_audiences",
            columns: new[] { "Audience", "ListingId" });

        migrationBuilder.CreateIndex(
            name: "IX_listing_images_ListingId_DisplayOrder",
            schema: "dbo",
            table: "listing_images",
            columns: new[] { "ListingId", "DisplayOrder" },
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_listing_images_StorageKey",
            schema: "dbo",
            table: "listing_images",
            column: "StorageKey",
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_listing_inquiries_ListingId_CreatedAt_Id",
            schema: "dbo",
            table: "listing_inquiries",
            columns: new[] { "ListingId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_listing_inquiries_TenantUserId_CreatedAt_Id",
            schema: "dbo",
            table: "listing_inquiries",
            columns: new[] { "TenantUserId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_requests_OpenedByUserId",
            schema: "dbo",
            table: "maintenance_requests",
            column: "OpenedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_requests_TenancyId_Status_Id",
            schema: "dbo",
            table: "maintenance_requests",
            columns: new[] { "TenancyId", "Status", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_updates_ActorUserId",
            schema: "dbo",
            table: "maintenance_updates",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_updates_RequestId_CreatedAt_Id",
            schema: "dbo",
            table: "maintenance_updates",
            columns: new[] { "RequestId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_maintenance_updates_RequestId_Filtered",
            schema: "dbo",
            table: "maintenance_updates",
            column: "RequestId",
            unique: true,
            filter: "[FromStatus] IS NULL");

        migrationBuilder.CreateIndex(
            name: "IX_moderation_history_AccountUserId_OccurredAt_Id",
            schema: "dbo",
            table: "moderation_history",
            columns: new[] { "AccountUserId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_moderation_history_ListingId_OccurredAt_Id",
            schema: "dbo",
            table: "moderation_history",
            columns: new[] { "ListingId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_moderation_history_ModeratorUserId",
            schema: "dbo",
            table: "moderation_history",
            column: "ModeratorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_payment_allocations_BillId",
            schema: "dbo",
            table: "payment_allocations",
            column: "BillId");

        migrationBuilder.CreateIndex(
            name: "IX_payment_allocations_PaymentId",
            schema: "dbo",
            table: "payment_allocations",
            column: "PaymentId",
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_payment_submissions_ReviewedByUserId",
            schema: "dbo",
            table: "payment_submissions",
            column: "ReviewedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_payment_submissions_SubmittedByUserId",
            schema: "dbo",
            table: "payment_submissions",
            column: "SubmittedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_payment_submissions_TargetBillId",
            schema: "dbo",
            table: "payment_submissions",
            column: "TargetBillId");

        migrationBuilder.CreateIndex(
            name: "IX_payment_submissions_TenancyId_Status_CreatedAt_Id",
            schema: "dbo",
            table: "payment_submissions",
            columns: new[] { "TenancyId", "Status", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_prepaid_ledger_BillId",
            schema: "dbo",
            table: "prepaid_ledger",
            column: "BillId");

        migrationBuilder.CreateIndex(
            name: "IX_prepaid_ledger_RecordedByUserId",
            schema: "dbo",
            table: "prepaid_ledger",
            column: "RecordedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_prepaid_ledger_TenancyId_RecordedAt_Id",
            schema: "dbo",
            table: "prepaid_ledger",
            columns: new[] { "TenancyId", "RecordedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_properties_CityTown_Area_Id",
            schema: "dbo",
            table: "properties",
            columns: new[] { "CityTown", "Area", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_properties_LandlordId_Id",
            schema: "dbo",
            table: "properties",
            columns: new[] { "LandlordId", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_receipts_PaymentId",
            schema: "dbo",
            table: "receipts",
            column: "PaymentId",
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_receipts_ReceiptNumber",
            schema: "dbo",
            table: "receipts",
            column: "ReceiptNumber",
            unique: true)
            .Annotation("SqlServer:Clustered", false);

        migrationBuilder.CreateIndex(
            name: "IX_rental_listings_Status_AvailabilityStatus_AvailableFrom_AdvertisedRent_Id",
            schema: "dbo",
            table: "rental_listings",
            columns: new[] { "Status", "AvailabilityStatus", "AvailableFrom", "AdvertisedRent", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_rental_listings_UnitId_CreatedAt_Id",
            schema: "dbo",
            table: "rental_listings",
            columns: new[] { "UnitId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_rental_listings_UnitId_Filtered",
            schema: "dbo",
            table: "rental_listings",
            column: "UnitId",
            unique: true,
            filter: "[Status] = 'Published'");

        migrationBuilder.CreateIndex(
            name: "IX_tenancies_TenantId_Status_Id",
            schema: "dbo",
            table: "tenancies",
            columns: new[] { "TenantId", "Status", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_tenancies_UnitId_Filtered",
            schema: "dbo",
            table: "tenancies",
            column: "UnitId",
            unique: true,
            filter: "[Status] = 'Active'");

        migrationBuilder.CreateIndex(
            name: "IX_tenancies_UnitId_Status_Id",
            schema: "dbo",
            table: "tenancies",
            columns: new[] { "UnitId", "Status", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_activity_ActorUserId",
            schema: "dbo",
            table: "tenancy_activity",
            column: "ActorUserId");

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_activity_AgreementId",
            schema: "dbo",
            table: "tenancy_activity",
            column: "AgreementId");

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_activity_TenancyId_OccurredAt_Id",
            schema: "dbo",
            table: "tenancy_activity",
            columns: new[] { "TenancyId", "OccurredAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_agreements_BillId",
            schema: "dbo",
            table: "tenancy_agreements",
            column: "BillId");

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_agreements_InitiatedByUserId",
            schema: "dbo",
            table: "tenancy_agreements",
            column: "InitiatedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_agreements_LandlordPartyId",
            schema: "dbo",
            table: "tenancy_agreements",
            column: "LandlordPartyId");

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_agreements_TenancyId_CreatedAt_Id",
            schema: "dbo",
            table: "tenancy_agreements",
            columns: new[] { "TenancyId", "CreatedAt", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_tenancy_agreements_TenantPartyId",
            schema: "dbo",
            table: "tenancy_agreements",
            column: "TenantPartyId");

        migrationBuilder.CreateIndex(
            name: "IX_units_Bedrooms_Bathrooms_Id",
            schema: "dbo",
            table: "units",
            columns: new[] { "Bedrooms", "Bathrooms", "Id" });

        migrationBuilder.CreateIndex(
            name: "IX_units_PropertyId_UnitLabel",
            schema: "dbo",
            table: "units",
            columns: new[] { "PropertyId", "UnitLabel" },
            unique: true)
            .Annotation("SqlServer:Clustered", false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "account_lifecycle_history",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "agreement_acceptances",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "AspNetUserClaims",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "AspNetUserLogins",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "AspNetUserTokens",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "bill_activity",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "bill_items",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "financial_activity",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "financial_command_results",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "inquiry_activity",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "inquiry_messages",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "listing_activity",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "listing_audiences",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "listing_images",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "maintenance_updates",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "moderation_history",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "receipts",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "tenancy_activity",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "payment_allocations",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "deposit_ledger",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "prepaid_ledger",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "listing_inquiries",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "maintenance_requests",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "tenancy_agreements",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "payment_submissions",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "rental_listings",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "bills",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "tenancies",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "units",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "properties",
            schema: "dbo");

        migrationBuilder.DropTable(
            name: "AspNetUsers",
            schema: "dbo");
    }
}
