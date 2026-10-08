IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(120) NOT NULL,
        [PrimaryRole] nvarchar(24) NOT NULL,
        [ApprovalStatus] nvarchar(24) NOT NULL,
        [IsEnabled] bit NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [UserName] nvarchar(256) NOT NULL,
        [NormalizedUserName] nvarchar(256) NOT NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) COLLATE Latin1_General_100_CI_AS NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(16) NOT NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_AspNetUsers_Approval] CHECK ([ApprovalStatus] IN ('PendingApproval','Approved')),
        CONSTRAINT [CK_AspNetUsers_Role] CHECK ([PrimaryRole] IN ('admin','landlord','tenant'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[account_lifecycle_history] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [AccountUserId] nvarchar(450) NOT NULL,
        [Source] nvarchar(48) NOT NULL,
        [OperatorIdentifier] nvarchar(200) NULL,
        [PreviousRole] nvarchar(24) NULL,
        [NewRole] nvarchar(24) NULL,
        [PreviousApproval] nvarchar(24) NULL,
        [NewApproval] nvarchar(24) NULL,
        [PreviousEnabled] bit NULL,
        [NewEnabled] bit NULL,
        CONSTRAINT [PK_account_lifecycle_history] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_account_lifecycle_history_Actor] CHECK (([EventType] IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NULL AND [OperatorIdentifier] IS NOT NULL AND LEN(LTRIM(RTRIM([OperatorIdentifier]))) > 0 AND LEN(LTRIM(RTRIM([Source]))) > 0) OR ([EventType] NOT IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NOT NULL)),
        CONSTRAINT [CK_account_lifecycle_history_Approval] CHECK (([PreviousApproval] IS NULL OR [PreviousApproval] IN ('PendingApproval','Approved')) AND ([NewApproval] IS NULL OR [NewApproval] IN ('PendingApproval','Approved'))),
        CONSTRAINT [CK_account_lifecycle_history_Approved] CHECK ([EventType] NOT IN ('Approved','BootstrapApproved') OR ([NewApproval] IS NOT NULL AND [NewApproval] = 'Approved' AND [NewRole] IS NOT NULL)),
        CONSTRAINT [CK_account_lifecycle_history_Enable] CHECK ([EventType] NOT IN ('Enabled','Disabled') OR ([PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([EventType] = 'Enabled' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1) OR ([EventType] = 'Disabled' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0)))),
        CONSTRAINT [CK_account_lifecycle_history_Event] CHECK ([EventType] IN ('Registered','CreatedByLandlord','DemoCreated','RoleAssigned','Approved','RoleChanged','Enabled','Disabled','BootstrapCreated','BootstrapApproved')),
        CONSTRAINT [CK_account_lifecycle_history_Reason] CHECK ([EventType] NOT IN ('RoleChanged','Enabled','Disabled') OR ([Reason] IS NOT NULL AND LEN(LTRIM(RTRIM([Reason]))) > 0)),
        CONSTRAINT [CK_account_lifecycle_history_Role] CHECK (([PreviousRole] IS NULL OR [PreviousRole] IN ('admin','landlord','tenant')) AND ([NewRole] IS NULL OR [NewRole] IN ('admin','landlord','tenant'))),
        CONSTRAINT [CK_account_lifecycle_history_RoleChange] CHECK ([EventType] <> 'RoleChanged' OR ([PreviousRole] IS NOT NULL AND [NewRole] IS NOT NULL AND [PreviousRole] IN ('landlord','tenant') AND [NewRole] IN ('landlord','tenant') AND [PreviousRole] <> [NewRole] AND [NewApproval] IS NOT NULL AND [NewApproval] = 'Approved')),
        CONSTRAINT [FK_account_lifecycle_history_AspNetUsers_AccountUserId] FOREIGN KEY ([AccountUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_account_lifecycle_history_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[AspNetUserLogins] (
        [LoginProvider] nvarchar(128) NOT NULL,
        [ProviderKey] nvarchar(128) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(128) NOT NULL,
        [Name] nvarchar(128) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY NONCLUSTERED ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[properties] (
        [Id] bigint NOT NULL IDENTITY,
        [LandlordId] nvarchar(450) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Address] nvarchar(255) NOT NULL,
        [Area] nvarchar(100) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [CityTown] nvarchar(100) COLLATE Latin1_General_100_CI_AS NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_properties] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_properties_Location] CHECK (LEN(LTRIM(RTRIM([Area]))) > 0 AND LEN(LTRIM(RTRIM([CityTown]))) > 0),
        CONSTRAINT [FK_properties_AspNetUsers_LandlordId] FOREIGN KEY ([LandlordId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[units] (
        [Id] bigint NOT NULL IDENTITY,
        [PropertyId] bigint NOT NULL,
        [UnitLabel] nvarchar(30) NOT NULL,
        [DefaultRent] decimal(12,2) NOT NULL,
        [PropertyType] nvarchar(100) COLLATE Latin1_General_100_CI_AS NULL,
        [Bedrooms] int NOT NULL,
        [Bathrooms] int NOT NULL,
        [Size] int NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_units] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_units_Bathrooms] CHECK ([Bathrooms] >= 1),
        CONSTRAINT [CK_units_Bedrooms] CHECK ([Bedrooms] >= 1),
        CONSTRAINT [CK_units_Rent] CHECK ([DefaultRent] >= 0),
        CONSTRAINT [CK_units_Size] CHECK ([Size] IS NULL OR [Size] > 0),
        CONSTRAINT [FK_units_properties_PropertyId] FOREIGN KEY ([PropertyId]) REFERENCES [dbo].[properties] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[rental_listings] (
        [Id] bigint NOT NULL IDENTITY,
        [UnitId] bigint NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [AdvertisedRent] decimal(12,2) NOT NULL,
        [Status] nvarchar(24) NOT NULL DEFAULT N'Draft',
        [AvailabilityStatus] nvarchar(24) NOT NULL DEFAULT N'Available',
        [AvailableFrom] date NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [PublishedAt] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_rental_listings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_rental_listings_Availability] CHECK ([AvailabilityStatus] IN ('Available','Not Available') AND ([AvailabilityStatus] <> 'Available' OR [AvailableFrom] IS NOT NULL)),
        CONSTRAINT [CK_rental_listings_Rent] CHECK ([AdvertisedRent] > 0),
        CONSTRAINT [CK_rental_listings_Status] CHECK ([Status] IN ('Draft','Published','Paused','Closed','Hidden')),
        CONSTRAINT [FK_rental_listings_units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[units] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[tenancies] (
        [Id] bigint NOT NULL IDENTITY,
        [UnitId] bigint NOT NULL,
        [TenantId] nvarchar(450) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NULL,
        [AgreedRent] decimal(12,2) NOT NULL,
        [BillingDay] tinyint NOT NULL,
        [Status] nvarchar(24) NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [ClosedAt] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_tenancies] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_tenancies_BillingDay] CHECK ([BillingDay] BETWEEN 1 AND 28),
        CONSTRAINT [CK_tenancies_Closure] CHECK (([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] <> 'Closed' AND [ClosedAt] IS NULL)),
        CONSTRAINT [CK_tenancies_Dates] CHECK ([EndDate] IS NULL OR [EndDate] >= [StartDate]),
        CONSTRAINT [CK_tenancies_Rent] CHECK ([AgreedRent] > 0),
        CONSTRAINT [CK_tenancies_Status] CHECK ([Status] IN ('Pending','Active','Closed')),
        CONSTRAINT [FK_tenancies_AspNetUsers_TenantId] FOREIGN KEY ([TenantId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_tenancies_units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [dbo].[units] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[listing_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [ListingId] bigint NOT NULL,
        [PreviousStatus] nvarchar(24) NULL,
        [NewStatus] nvarchar(24) NULL,
        CONSTRAINT [PK_listing_activity] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_listing_activity_Event] CHECK ([EventType] IN ('Created','Published','Paused','Closed')),
        CONSTRAINT [CK_listing_activity_Shape] CHECK (([EventType] = 'Created' AND [PreviousStatus] IS NULL) OR ([EventType] = 'Published' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Published') OR ([EventType] = 'Paused' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Paused') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Closed')),
        CONSTRAINT [CK_listing_activity_States] CHECK ([NewStatus] IS NOT NULL AND [NewStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden'))),
        CONSTRAINT [FK_listing_activity_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_listing_activity_rental_listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [dbo].[rental_listings] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[listing_audiences] (
        [ListingId] bigint NOT NULL,
        [Audience] nvarchar(24) NOT NULL,
        CONSTRAINT [PK_listing_audiences] PRIMARY KEY ([ListingId], [Audience]),
        CONSTRAINT [CK_listing_audiences_Audience] CHECK ([Audience] IN ('Bachelor','Sub-let','Small Family','Large Family')),
        CONSTRAINT [FK_listing_audiences_rental_listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [dbo].[rental_listings] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[listing_images] (
        [Id] bigint NOT NULL IDENTITY,
        [ListingId] bigint NOT NULL,
        [StorageKey] nvarchar(500) COLLATE Latin1_General_100_BIN2 NOT NULL,
        [FileFormat] varchar(4) NOT NULL,
        [FileSizeBytes] bigint NOT NULL,
        [DisplayOrder] tinyint NOT NULL,
        [Caption] nvarchar(500) NULL,
        [CreatedAt] datetime2(7) NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_listing_images] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_listing_images_Caption] CHECK ([Caption] IS NULL OR LEN(LTRIM(RTRIM([Caption]))) > 0),
        CONSTRAINT [CK_listing_images_Format] CHECK ([FileFormat] IN ('JPEG','PNG')),
        CONSTRAINT [CK_listing_images_Order] CHECK ([DisplayOrder] BETWEEN 1 AND 4),
        CONSTRAINT [CK_listing_images_Size] CHECK ([FileSizeBytes] > 0 AND [FileSizeBytes] <= 4194304),
        CONSTRAINT [FK_listing_images_rental_listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [dbo].[rental_listings] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[listing_inquiries] (
        [Id] bigint NOT NULL IDENTITY,
        [ListingId] bigint NOT NULL,
        [TenantUserId] nvarchar(450) NOT NULL,
        [Status] nvarchar(24) NOT NULL DEFAULT N'Open',
        [CreatedAt] datetime2(7) NOT NULL,
        [ClosedAt] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_listing_inquiries] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_listing_inquiries_Closure] CHECK (([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] = 'Open' AND [ClosedAt] IS NULL)),
        CONSTRAINT [CK_listing_inquiries_Status] CHECK ([Status] IN ('Open','Closed')),
        CONSTRAINT [FK_listing_inquiries_AspNetUsers_TenantUserId] FOREIGN KEY ([TenantUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_listing_inquiries_rental_listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [dbo].[rental_listings] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[moderation_history] (
        [Id] bigint NOT NULL IDENTITY,
        [ListingId] bigint NULL,
        [AccountUserId] nvarchar(450) NULL,
        [ModeratorUserId] nvarchar(450) NOT NULL,
        [Action] nvarchar(24) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [PreviousStatus] nvarchar(24) NULL,
        [NewStatus] nvarchar(24) NULL,
        [PreviousEnabled] bit NULL,
        [NewEnabled] bit NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_moderation_history] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_moderation_history_Reason] CHECK (LEN(LTRIM(RTRIM([Reason]))) > 0),
        CONSTRAINT [CK_moderation_history_Shape] CHECK (([ListingId] IS NOT NULL AND [AccountUserId] IS NULL AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND [NewStatus] IS NOT NULL AND [PreviousEnabled] IS NULL AND [NewEnabled] IS NULL AND (([Action] = 'Hide' AND [NewStatus] = 'Hidden') OR ([Action] = 'Restore' AND [PreviousStatus] = 'Hidden' AND [NewStatus] = 'Paused'))) OR ([ListingId] IS NULL AND [AccountUserId] IS NOT NULL AND [PreviousStatus] IS NULL AND [NewStatus] IS NULL AND [PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([Action] = 'Disable' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0) OR ([Action] = 'Enable' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1)))),
        CONSTRAINT [FK_moderation_history_AspNetUsers_AccountUserId] FOREIGN KEY ([AccountUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_moderation_history_AspNetUsers_ModeratorUserId] FOREIGN KEY ([ModeratorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_moderation_history_rental_listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [dbo].[rental_listings] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[bills] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [BillingMonth] date NOT NULL,
        [DueDate] date NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_bills] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_bills_Month] CHECK (DAY([BillingMonth]) = 1),
        CONSTRAINT [FK_bills_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[deposit_ledger] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [EntryType] nvarchar(24) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [Note] nvarchar(255) NULL,
        [RecordedAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_deposit_ledger] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_deposit_ledger_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_deposit_ledger_Type] CHECK ([EntryType] IN ('received','refunded')),
        CONSTRAINT [FK_deposit_ledger_AspNetUsers_RecordedByUserId] FOREIGN KEY ([RecordedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_deposit_ledger_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[maintenance_requests] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [OpenedByUserId] nvarchar(450) NOT NULL,
        [Category] nvarchar(24) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Status] nvarchar(24) NOT NULL DEFAULT N'open',
        [CreatedAt] datetime2(7) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_maintenance_requests] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_maintenance_requests_Category] CHECK ([Category] IN ('plumbing','electricity','structure','other')),
        CONSTRAINT [CK_maintenance_requests_Status] CHECK ([Status] IN ('open','in_progress','resolved')),
        CONSTRAINT [FK_maintenance_requests_AspNetUsers_OpenedByUserId] FOREIGN KEY ([OpenedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_maintenance_requests_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[inquiry_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [InquiryId] bigint NOT NULL,
        [PreviousStatus] nvarchar(24) NULL,
        [NewStatus] nvarchar(24) NULL,
        CONSTRAINT [PK_inquiry_activity] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_inquiry_activity_Event] CHECK ([EventType] IN ('Created','Closed','Reopened')),
        CONSTRAINT [CK_inquiry_activity_Shape] CHECK ([NewStatus] IS NOT NULL AND (([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] = 'Open') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Open' AND [NewStatus] = 'Closed') OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] = 'Open'))),
        CONSTRAINT [FK_inquiry_activity_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_inquiry_activity_listing_inquiries_InquiryId] FOREIGN KEY ([InquiryId]) REFERENCES [dbo].[listing_inquiries] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[inquiry_messages] (
        [Id] bigint NOT NULL IDENTITY,
        [InquiryId] bigint NOT NULL,
        [SenderUserId] nvarchar(450) NOT NULL,
        [Body] nvarchar(2000) NOT NULL,
        [SentAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_inquiry_messages] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_inquiry_messages_Body] CHECK (LEN(LTRIM(RTRIM([Body]))) > 0),
        CONSTRAINT [FK_inquiry_messages_AspNetUsers_SenderUserId] FOREIGN KEY ([SenderUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_inquiry_messages_listing_inquiries_InquiryId] FOREIGN KEY ([InquiryId]) REFERENCES [dbo].[listing_inquiries] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[bill_items] (
        [Id] bigint NOT NULL IDENTITY,
        [BillId] bigint NOT NULL,
        [ChargeType] nvarchar(24) NOT NULL,
        [Description] nvarchar(160) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_bill_items] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_bill_items_Amount] CHECK ([Amount] >= 0),
        CONSTRAINT [CK_bill_items_Type] CHECK ([ChargeType] IN ('rent','electricity','water','service','other')),
        CONSTRAINT [FK_bill_items_bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [dbo].[bills] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[payment_submissions] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [TargetBillId] bigint NOT NULL,
        [SubmittedByUserId] nvarchar(450) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [PaymentDate] date NOT NULL,
        [Method] nvarchar(24) NOT NULL,
        [ReferenceNote] nvarchar(120) NULL,
        [Status] nvarchar(24) NOT NULL DEFAULT N'submitted',
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewedAt] datetime2(7) NULL,
        [ConfirmationNote] nvarchar(500) NULL,
        [RejectionReason] nvarchar(255) NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_payment_submissions] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_payment_submissions_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_payment_submissions_Method] CHECK ([Method] IN ('cash','bank','bkash','nagad','other')),
        CONSTRAINT [CK_payment_submissions_Review] CHECK (([Status] = 'submitted' AND [ReviewedByUserId] IS NULL AND [ReviewedAt] IS NULL AND [ConfirmationNote] IS NULL AND [RejectionReason] IS NULL) OR ([Status] = 'confirmed' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ConfirmationNote] IS NOT NULL AND LEN(LTRIM(RTRIM([ConfirmationNote]))) > 0 AND [RejectionReason] IS NULL) OR ([Status] = 'rejected' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [RejectionReason] IS NOT NULL AND LEN(LTRIM(RTRIM([RejectionReason]))) > 0 AND [ConfirmationNote] IS NULL)),
        CONSTRAINT [CK_payment_submissions_Reviewer] CHECK ([ReviewedByUserId] IS NULL OR [ReviewedByUserId] <> [SubmittedByUserId]),
        CONSTRAINT [FK_payment_submissions_AspNetUsers_ReviewedByUserId] FOREIGN KEY ([ReviewedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_payment_submissions_AspNetUsers_SubmittedByUserId] FOREIGN KEY ([SubmittedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_payment_submissions_bills_TargetBillId] FOREIGN KEY ([TargetBillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_payment_submissions_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[prepaid_ledger] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [BillId] bigint NULL,
        [EntryType] nvarchar(24) NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [Note] nvarchar(255) NULL,
        [RecordedAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_prepaid_ledger] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_prepaid_ledger_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_prepaid_ledger_Bill] CHECK ([EntryType] <> 'applied' OR [BillId] IS NOT NULL),
        CONSTRAINT [CK_prepaid_ledger_Type] CHECK ([EntryType] IN ('received','applied','refunded')),
        CONSTRAINT [FK_prepaid_ledger_AspNetUsers_RecordedByUserId] FOREIGN KEY ([RecordedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_prepaid_ledger_bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_prepaid_ledger_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[tenancy_agreements] (
        [Id] bigint NOT NULL IDENTITY,
        [TenancyId] bigint NOT NULL,
        [Kind] nvarchar(24) NOT NULL,
        [AgreementText] nvarchar(2000) NOT NULL,
        [InitiatedByUserId] nvarchar(450) NOT NULL,
        [LandlordPartyId] nvarchar(450) NOT NULL,
        [TenantPartyId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [BillId] bigint NULL,
        [PreviousDueDate] date NULL,
        [ProposedDueDate] date NULL,
        [ExpectedTenancyStatus] nvarchar(24) NULL,
        [AppliedAt] datetime2(7) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_tenancy_agreements] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_tenancy_agreements_Parties] CHECK ([LandlordPartyId] <> [TenantPartyId]),
        CONSTRAINT [CK_tenancy_agreements_Shape] CHECK (([Kind] = 'DueDateChange' AND [BillId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [ProposedDueDate] IS NOT NULL AND [ExpectedTenancyStatus] IS NULL) OR ([Kind] = 'Reopen' AND [BillId] IS NULL AND [PreviousDueDate] IS NULL AND [ProposedDueDate] IS NULL AND [ExpectedTenancyStatus] IS NOT NULL AND [ExpectedTenancyStatus] = 'Closed')),
        CONSTRAINT [CK_tenancy_agreements_Text] CHECK (LEN(LTRIM(RTRIM([AgreementText]))) > 0),
        CONSTRAINT [FK_tenancy_agreements_AspNetUsers_InitiatedByUserId] FOREIGN KEY ([InitiatedByUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_tenancy_agreements_AspNetUsers_LandlordPartyId] FOREIGN KEY ([LandlordPartyId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_tenancy_agreements_AspNetUsers_TenantPartyId] FOREIGN KEY ([TenantPartyId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_tenancy_agreements_bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_tenancy_agreements_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[maintenance_updates] (
        [Id] bigint NOT NULL IDENTITY,
        [RequestId] bigint NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [FromStatus] nvarchar(20) NULL,
        [ToStatus] nvarchar(20) NOT NULL,
        [Note] nvarchar(255) NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_maintenance_updates] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_maintenance_updates_Opening] CHECK ([FromStatus] IS NOT NULL OR [ToStatus] = 'open'),
        CONSTRAINT [CK_maintenance_updates_Status] CHECK ([ToStatus] IN ('open','in_progress','resolved') AND ([FromStatus] IS NULL OR [FromStatus] IN ('open','in_progress','resolved'))),
        CONSTRAINT [FK_maintenance_updates_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_maintenance_updates_maintenance_requests_RequestId] FOREIGN KEY ([RequestId]) REFERENCES [dbo].[maintenance_requests] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[payment_allocations] (
        [Id] bigint NOT NULL IDENTITY,
        [PaymentId] bigint NOT NULL,
        [BillId] bigint NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_payment_allocations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_payment_allocations_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [FK_payment_allocations_bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_payment_allocations_payment_submissions_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[payment_submissions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[receipts] (
        [Id] bigint NOT NULL IDENTITY,
        [PaymentId] bigint NOT NULL,
        [ReceiptNumber] AS CONVERT(nvarchar(32), N'RCP-' + CONVERT(nvarchar(20), [Id])) PERSISTED,
        [IssuedAt] datetime2(7) NOT NULL,
        [ConfirmedAmount] decimal(12,2) NOT NULL,
        [Currency] char(3) NOT NULL,
        [PaymentMethod] nvarchar(24) NOT NULL,
        [TenantNameSnapshot] nvarchar(120) NOT NULL,
        [LandlordNameSnapshot] nvarchar(120) NOT NULL,
        [PropertyNameSnapshot] nvarchar(120) NOT NULL,
        [UnitLabelSnapshot] nvarchar(30) NOT NULL,
        [BillDescriptionSnapshot] nvarchar(max) NOT NULL,
        [BillingMonthSnapshot] date NOT NULL,
        CONSTRAINT [PK_receipts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_receipts_Amount] CHECK ([ConfirmedAmount] > 0),
        CONSTRAINT [CK_receipts_Currency] CHECK ([Currency] = 'BDT'),
        CONSTRAINT [CK_receipts_Method] CHECK ([PaymentMethod] IN ('cash','bank','bkash','nagad','other')),
        CONSTRAINT [CK_receipts_Month] CHECK (DAY([BillingMonthSnapshot]) = 1),
        CONSTRAINT [FK_receipts_payment_submissions_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[payment_submissions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[financial_command_results] (
        [Id] bigint NOT NULL IDENTITY,
        [ActorUserId] nvarchar(450) NOT NULL,
        [Operation] varchar(48) NOT NULL,
        [IdempotencyKey] uniqueidentifier NOT NULL,
        [TenancyId] bigint NOT NULL,
        [RequestPaymentId] bigint NULL,
        [RequestBillId] bigint NULL,
        [RequestFingerprint] binary(32) NOT NULL,
        [ProcessingStatus] varchar(16) NOT NULL,
        [CreatedAt] datetime2(7) NOT NULL,
        [ProcessedAt] datetime2(7) NULL,
        [ResultPaymentId] bigint NULL,
        [ResultPrepaidEntryId] bigint NULL,
        [ResultDepositEntryId] bigint NULL,
        CONSTRAINT [PK_financial_command_results] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_financial_command_results_Operation] CHECK ([Operation] IN ('ConfirmPayment','RejectPayment','ReceivePrepaid','ApplyPrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit')),
        CONSTRAINT [CK_financial_command_results_Request] CHECK (([Operation] IN ('ConfirmPayment','RejectPayment') AND [RequestPaymentId] IS NOT NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] = 'ApplyPrepaid' AND [RequestPaymentId] IS NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] IN ('ReceivePrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit') AND [RequestPaymentId] IS NULL AND ([Operation] IN ('ReceivePrepaid','RefundPrepaid') OR [RequestBillId] IS NULL))),
        CONSTRAINT [CK_financial_command_results_State] CHECK (([ProcessingStatus] = 'Processing' AND [ProcessedAt] IS NULL AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([ProcessingStatus] = 'Succeeded' AND [ProcessedAt] IS NOT NULL AND (([Operation] IN ('ConfirmPayment','RejectPayment') AND [ResultPaymentId] IS NOT NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceivePrepaid','ApplyPrepaid','RefundPrepaid') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NOT NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceiveDeposit','RefundDeposit') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NOT NULL)))),
        CONSTRAINT [FK_financial_command_results_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_financial_command_results_bills_RequestBillId] FOREIGN KEY ([RequestBillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_financial_command_results_deposit_ledger_ResultDepositEntryId] FOREIGN KEY ([ResultDepositEntryId]) REFERENCES [dbo].[deposit_ledger] ([Id]),
        CONSTRAINT [FK_financial_command_results_payment_submissions_RequestPaymentId] FOREIGN KEY ([RequestPaymentId]) REFERENCES [dbo].[payment_submissions] ([Id]),
        CONSTRAINT [FK_financial_command_results_payment_submissions_ResultPaymentId] FOREIGN KEY ([ResultPaymentId]) REFERENCES [dbo].[payment_submissions] ([Id]),
        CONSTRAINT [FK_financial_command_results_prepaid_ledger_ResultPrepaidEntryId] FOREIGN KEY ([ResultPrepaidEntryId]) REFERENCES [dbo].[prepaid_ledger] ([Id]),
        CONSTRAINT [FK_financial_command_results_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[agreement_acceptances] (
        [AgreementId] bigint NOT NULL,
        [ParticipantUserId] nvarchar(450) NOT NULL,
        [AcceptedAt] datetime2(7) NOT NULL,
        CONSTRAINT [PK_agreement_acceptances] PRIMARY KEY NONCLUSTERED ([AgreementId], [ParticipantUserId]),
        CONSTRAINT [FK_agreement_acceptances_AspNetUsers_ParticipantUserId] FOREIGN KEY ([ParticipantUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_agreement_acceptances_tenancy_agreements_AgreementId] FOREIGN KEY ([AgreementId]) REFERENCES [dbo].[tenancy_agreements] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[tenancy_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [TenancyId] bigint NOT NULL,
        [PreviousStatus] nvarchar(24) NULL,
        [NewStatus] nvarchar(24) NULL,
        [AgreementId] bigint NULL,
        [StartDate] date NULL,
        [EndDate] date NULL,
        CONSTRAINT [PK_tenancy_activity] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_tenancy_activity_Event] CHECK ([EventType] IN ('Created','Activated','Closed','PendingCancelled','Reopened')),
        CONSTRAINT [CK_tenancy_activity_Shape] CHECK (([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NULL) OR ([EventType] = 'Activated' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Active' AND [AgreementId] IS NULL) OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Active' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'PendingCancelled' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NOT NULL)),
        CONSTRAINT [CK_tenancy_activity_States] CHECK ([NewStatus] IS NOT NULL AND [NewStatus] IN ('Pending','Active','Closed') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Pending','Active','Closed'))),
        CONSTRAINT [FK_tenancy_activity_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_tenancy_activity_tenancies_TenancyId] FOREIGN KEY ([TenancyId]) REFERENCES [dbo].[tenancies] ([Id]),
        CONSTRAINT [FK_tenancy_activity_tenancy_agreements_AgreementId] FOREIGN KEY ([AgreementId]) REFERENCES [dbo].[tenancy_agreements] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[bill_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [BillId] bigint NOT NULL,
        [PaymentId] bigint NULL,
        [AllocationId] bigint NULL,
        [PrepaidEntryId] bigint NULL,
        [AgreementId] bigint NULL,
        [PreviousDueDate] date NULL,
        [NewDueDate] date NULL,
        [Amount] decimal(12,2) NULL,
        CONSTRAINT [PK_bill_activity] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_bill_activity_Amount] CHECK ([Amount] IS NULL OR [Amount] >= 0),
        CONSTRAINT [CK_bill_activity_Dates] CHECK ([EventType] = 'DueDateChanged' OR ([PreviousDueDate] IS NULL AND [NewDueDate] IS NULL)),
        CONSTRAINT [CK_bill_activity_Event] CHECK ([EventType] IN ('Created','PaymentConfirmed','PaymentRejected','PaymentAllocated','PrepaidApplied','DueDateChanged')),
        CONSTRAINT [CK_bill_activity_Shape] CHECK (([EventType] = 'Created' AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] IN ('PaymentConfirmed','PaymentRejected') AND [PaymentId] IS NOT NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PaymentAllocated' AND [AllocationId] IS NOT NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PrepaidApplied' AND [PrepaidEntryId] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'DueDateChanged' AND [AgreementId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [NewDueDate] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL)),
        CONSTRAINT [FK_bill_activity_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_bill_activity_bills_BillId] FOREIGN KEY ([BillId]) REFERENCES [dbo].[bills] ([Id]),
        CONSTRAINT [FK_bill_activity_payment_allocations_AllocationId] FOREIGN KEY ([AllocationId]) REFERENCES [dbo].[payment_allocations] ([Id]),
        CONSTRAINT [FK_bill_activity_payment_submissions_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[payment_submissions] ([Id]),
        CONSTRAINT [FK_bill_activity_prepaid_ledger_PrepaidEntryId] FOREIGN KEY ([PrepaidEntryId]) REFERENCES [dbo].[prepaid_ledger] ([Id]),
        CONSTRAINT [FK_bill_activity_tenancy_agreements_AgreementId] FOREIGN KEY ([AgreementId]) REFERENCES [dbo].[tenancy_agreements] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE TABLE [dbo].[financial_activity] (
        [Id] bigint NOT NULL IDENTITY,
        [EventType] nvarchar(48) NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAt] datetime2(7) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [PaymentId] bigint NULL,
        [AllocationId] bigint NULL,
        [PrepaidEntryId] bigint NULL,
        [DepositEntryId] bigint NULL,
        [Amount] decimal(12,2) NULL,
        CONSTRAINT [PK_financial_activity] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_financial_activity_Amount] CHECK ([Amount] IS NULL OR [Amount] > 0),
        CONSTRAINT [CK_financial_activity_Event] CHECK ([EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected','AllocationCreated','PrepaidReceived','PrepaidApplied','PrepaidRefunded','DepositReceived','DepositRefunded')),
        CONSTRAINT [CK_financial_activity_Shape] CHECK (([EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected') AND [PaymentId] IS NOT NULL) OR ([EventType] = 'AllocationCreated' AND [AllocationId] IS NOT NULL) OR ([EventType] IN ('PrepaidReceived','PrepaidApplied','PrepaidRefunded') AND [PrepaidEntryId] IS NOT NULL) OR ([EventType] IN ('DepositReceived','DepositRefunded') AND [DepositEntryId] IS NOT NULL)),
        CONSTRAINT [CK_financial_activity_Source] CHECK ((CASE WHEN [PaymentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [AllocationId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PrepaidEntryId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DepositEntryId] IS NULL THEN 0 ELSE 1 END) = 1),
        CONSTRAINT [FK_financial_activity_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [dbo].[AspNetUsers] ([Id]),
        CONSTRAINT [FK_financial_activity_deposit_ledger_DepositEntryId] FOREIGN KEY ([DepositEntryId]) REFERENCES [dbo].[deposit_ledger] ([Id]),
        CONSTRAINT [FK_financial_activity_payment_allocations_AllocationId] FOREIGN KEY ([AllocationId]) REFERENCES [dbo].[payment_allocations] ([Id]),
        CONSTRAINT [FK_financial_activity_payment_submissions_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [dbo].[payment_submissions] ([Id]),
        CONSTRAINT [FK_financial_activity_prepaid_ledger_PrepaidEntryId] FOREIGN KEY ([PrepaidEntryId]) REFERENCES [dbo].[prepaid_ledger] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_account_lifecycle_history_AccountUserId_OccurredAt_Id] ON [dbo].[account_lifecycle_history] ([AccountUserId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_account_lifecycle_history_ActorUserId] ON [dbo].[account_lifecycle_history] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_agreement_acceptances_ParticipantUserId] ON [dbo].[agreement_acceptances] ([ParticipantUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AspNetUsers_PhoneNumber] ON [dbo].[AspNetUsers] ([PhoneNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_AspNetUsers_PrimaryRole_ApprovalStatus_IsEnabled_Id] ON [dbo].[AspNetUsers] ([PrimaryRole], [ApprovalStatus], [IsEnabled], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_ActorUserId] ON [dbo].[bill_activity] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_AgreementId] ON [dbo].[bill_activity] ([AgreementId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_AllocationId] ON [dbo].[bill_activity] ([AllocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_BillId_OccurredAt_Id] ON [dbo].[bill_activity] ([BillId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_PaymentId] ON [dbo].[bill_activity] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_activity_PrepaidEntryId] ON [dbo].[bill_activity] ([PrepaidEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bill_items_BillId] ON [dbo].[bill_items] ([BillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_bills_DueDate_TenancyId_Id] ON [dbo].[bills] ([DueDate], [TenancyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_bills_TenancyId_BillingMonth] ON [dbo].[bills] ([TenancyId], [BillingMonth]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_deposit_ledger_RecordedByUserId] ON [dbo].[deposit_ledger] ([RecordedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_deposit_ledger_TenancyId_RecordedAt_Id] ON [dbo].[deposit_ledger] ([TenancyId], [RecordedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_activity_ActorUserId] ON [dbo].[financial_activity] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_activity_AllocationId_OccurredAt_Id] ON [dbo].[financial_activity] ([AllocationId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_activity_DepositEntryId_OccurredAt_Id] ON [dbo].[financial_activity] ([DepositEntryId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_activity_PaymentId_OccurredAt_Id] ON [dbo].[financial_activity] ([PaymentId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_activity_PrepaidEntryId_OccurredAt_Id] ON [dbo].[financial_activity] ([PrepaidEntryId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_financial_command_results_ActorUserId_Operation_IdempotencyKey] ON [dbo].[financial_command_results] ([ActorUserId], [Operation], [IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_RequestBillId] ON [dbo].[financial_command_results] ([RequestBillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_RequestPaymentId] ON [dbo].[financial_command_results] ([RequestPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_ResultDepositEntryId] ON [dbo].[financial_command_results] ([ResultDepositEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_ResultPaymentId] ON [dbo].[financial_command_results] ([ResultPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_ResultPrepaidEntryId] ON [dbo].[financial_command_results] ([ResultPrepaidEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_financial_command_results_TenancyId] ON [dbo].[financial_command_results] ([TenancyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_inquiry_activity_ActorUserId] ON [dbo].[inquiry_activity] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_inquiry_activity_InquiryId_OccurredAt_Id] ON [dbo].[inquiry_activity] ([InquiryId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_inquiry_messages_InquiryId_SentAt_Id] ON [dbo].[inquiry_messages] ([InquiryId], [SentAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_inquiry_messages_SenderUserId] ON [dbo].[inquiry_messages] ([SenderUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_listing_activity_ActorUserId] ON [dbo].[listing_activity] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_listing_activity_ListingId_OccurredAt_Id] ON [dbo].[listing_activity] ([ListingId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_listing_audiences_Audience_ListingId] ON [dbo].[listing_audiences] ([Audience], [ListingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_listing_images_ListingId_DisplayOrder] ON [dbo].[listing_images] ([ListingId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_listing_images_StorageKey] ON [dbo].[listing_images] ([StorageKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_listing_inquiries_ListingId_CreatedAt_Id] ON [dbo].[listing_inquiries] ([ListingId], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_listing_inquiries_TenantUserId_CreatedAt_Id] ON [dbo].[listing_inquiries] ([TenantUserId], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_maintenance_requests_OpenedByUserId] ON [dbo].[maintenance_requests] ([OpenedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_maintenance_requests_TenancyId_Status_Id] ON [dbo].[maintenance_requests] ([TenancyId], [Status], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_maintenance_updates_ActorUserId] ON [dbo].[maintenance_updates] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_maintenance_updates_RequestId_CreatedAt_Id] ON [dbo].[maintenance_updates] ([RequestId], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_maintenance_updates_RequestId_Filtered] ON [dbo].[maintenance_updates] ([RequestId]) WHERE [FromStatus] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_moderation_history_AccountUserId_OccurredAt_Id] ON [dbo].[moderation_history] ([AccountUserId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_moderation_history_ListingId_OccurredAt_Id] ON [dbo].[moderation_history] ([ListingId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_moderation_history_ModeratorUserId] ON [dbo].[moderation_history] ([ModeratorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_payment_allocations_BillId] ON [dbo].[payment_allocations] ([BillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_payment_allocations_PaymentId] ON [dbo].[payment_allocations] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_payment_submissions_ReviewedByUserId] ON [dbo].[payment_submissions] ([ReviewedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_payment_submissions_SubmittedByUserId] ON [dbo].[payment_submissions] ([SubmittedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_payment_submissions_TargetBillId] ON [dbo].[payment_submissions] ([TargetBillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_payment_submissions_TenancyId_Status_CreatedAt_Id] ON [dbo].[payment_submissions] ([TenancyId], [Status], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_prepaid_ledger_BillId] ON [dbo].[prepaid_ledger] ([BillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_prepaid_ledger_RecordedByUserId] ON [dbo].[prepaid_ledger] ([RecordedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_prepaid_ledger_TenancyId_RecordedAt_Id] ON [dbo].[prepaid_ledger] ([TenancyId], [RecordedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_properties_CityTown_Area_Id] ON [dbo].[properties] ([CityTown], [Area], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_properties_LandlordId_Id] ON [dbo].[properties] ([LandlordId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_receipts_PaymentId] ON [dbo].[receipts] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_receipts_ReceiptNumber] ON [dbo].[receipts] ([ReceiptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_rental_listings_Status_AvailabilityStatus_AvailableFrom_AdvertisedRent_Id] ON [dbo].[rental_listings] ([Status], [AvailabilityStatus], [AvailableFrom], [AdvertisedRent], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_rental_listings_UnitId_CreatedAt_Id] ON [dbo].[rental_listings] ([UnitId], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_rental_listings_UnitId_Filtered] ON [dbo].[rental_listings] ([UnitId]) WHERE [Status] = ''Published''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancies_TenantId_Status_Id] ON [dbo].[tenancies] ([TenantId], [Status], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_tenancies_UnitId_Filtered] ON [dbo].[tenancies] ([UnitId]) WHERE [Status] = ''Active''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancies_UnitId_Status_Id] ON [dbo].[tenancies] ([UnitId], [Status], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_activity_ActorUserId] ON [dbo].[tenancy_activity] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_activity_AgreementId] ON [dbo].[tenancy_activity] ([AgreementId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_activity_TenancyId_OccurredAt_Id] ON [dbo].[tenancy_activity] ([TenancyId], [OccurredAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_agreements_BillId] ON [dbo].[tenancy_agreements] ([BillId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_agreements_InitiatedByUserId] ON [dbo].[tenancy_agreements] ([InitiatedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_agreements_LandlordPartyId] ON [dbo].[tenancy_agreements] ([LandlordPartyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_agreements_TenancyId_CreatedAt_Id] ON [dbo].[tenancy_agreements] ([TenancyId], [CreatedAt], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_tenancy_agreements_TenantPartyId] ON [dbo].[tenancy_agreements] ([TenantPartyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE INDEX [IX_units_Bedrooms_Bathrooms_Id] ON [dbo].[units] ([Bedrooms], [Bathrooms], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [IX_units_PropertyId_UnitLabel] ON [dbo].[units] ([PropertyId], [UnitLabel]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261004172636_InitialSchema'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261004172636_InitialSchema', N'10.0.12');
END;

COMMIT;
GO

