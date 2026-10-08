using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Administration;
using BashaHishab.Domain.Advances;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Inquiries;
using BashaHishab.Domain.Maintenance;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence.Configurations;

// Structural mapping only. Cross-row invariants and permissions require application transactions.
internal static class DatabaseSchemaConfiguration
{
    internal static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");
        ConfigureIdentity(modelBuilder);
        ConfigureProperty(modelBuilder);
        ConfigureUnit(modelBuilder);
        ConfigureRentalListing(modelBuilder);
        ConfigureListingAudience(modelBuilder);
        ConfigureListingImage(modelBuilder);
        ConfigureTenancy(modelBuilder);
        ConfigureTenancyAgreement(modelBuilder);
        ConfigureAgreementAcceptance(modelBuilder);
        ConfigureBill(modelBuilder);
        ConfigureBillItem(modelBuilder);
        ConfigurePaymentSubmission(modelBuilder);
        ConfigurePaymentAllocation(modelBuilder);
        ConfigureReceipt(modelBuilder);
        ConfigurePrepaidLedgerEntry(modelBuilder);
        ConfigureDepositLedgerEntry(modelBuilder);
        ConfigureMaintenanceRequest(modelBuilder);
        ConfigureMaintenanceUpdate(modelBuilder);
        ConfigureListingInquiry(modelBuilder);
        ConfigureInquiryMessage(modelBuilder);
        ConfigureBillActivity(modelBuilder);
        ConfigureTenancyActivity(modelBuilder);
        ConfigureAccountLifecycleEvent(modelBuilder);
        ConfigureFinancialActivity(modelBuilder);
        ConfigureListingActivity(modelBuilder);
        ConfigureInquiryActivity(modelBuilder);
        ConfigureModerationEvent(modelBuilder);
        ConfigureFinancialCommandResult(modelBuilder);
    }

    private static void ConfigureIdentity(ModelBuilder modelBuilder)
    {
        var user = modelBuilder.Entity<ApplicationUser>();
        user.ToTable("AspNetUsers", table =>
        {
            table.HasCheckConstraint("CK_AspNetUsers_Role", "[PrimaryRole] IN ('admin','landlord','tenant')");
            table.HasCheckConstraint("CK_AspNetUsers_Approval", "[ApprovalStatus] IN ('PendingApproval','Approved')");
        });
        user.Property(x => x.Id).HasMaxLength(450);
        user.Property(x => x.FullName).HasMaxLength(120).IsRequired();
        user.Property(x => x.PrimaryRole).HasMaxLength(24).IsRequired();
        user.Property(x => x.ApprovalStatus).HasMaxLength(24).IsRequired();
        user.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        user.Property(x => x.Email).HasMaxLength(256);
        user.Property(x => x.NormalizedEmail).HasMaxLength(256).UseCollation("Latin1_General_100_CI_AS");
        user.Property(x => x.PhoneNumber).HasMaxLength(16).IsRequired();
        user.Property(x => x.UserName).HasMaxLength(256).IsRequired();
        user.Property(x => x.NormalizedUserName).HasMaxLength(256).IsRequired();
        user.HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL").HasDatabaseName("EmailIndex");
        user.HasIndex(x => x.PhoneNumber).IsUnique();
        user.HasIndex(x => new { x.PrimaryRole, x.ApprovalStatus, x.IsEnabled, x.Id });
        var login = modelBuilder.Entity<IdentityUserLogin<string>>();
        login.Property(x => x.UserId).HasMaxLength(450);
        login.Property(x => x.LoginProvider).HasMaxLength(128);
        login.Property(x => x.ProviderKey).HasMaxLength(128);
        var token = modelBuilder.Entity<IdentityUserToken<string>>();
        token.Property(x => x.UserId).HasMaxLength(450);
        token.Property(x => x.LoginProvider).HasMaxLength(128);
        token.Property(x => x.Name).HasMaxLength(128);
        token.HasKey(x => new { x.UserId, x.LoginProvider, x.Name }).IsClustered(false);
        modelBuilder.Entity<IdentityUserClaim<string>>().Property(x => x.UserId).HasMaxLength(450);
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            foreach (var foreignKey in entity.GetForeignKeys())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.NoAction;
            }
        }
    }

    private static void ConfigureProperty(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Property>();
        entity.ToTable("properties", table =>
        {
            table.HasCheckConstraint("CK_properties_Location", "LEN(LTRIM(RTRIM([Area]))) > 0 AND LEN(LTRIM(RTRIM([CityTown]))) > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.LandlordId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Name).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
        entity.Property(x => x.Address).HasColumnType("nvarchar(255)").HasMaxLength(255).IsRequired();
        entity.Property(x => x.Area).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired().UseCollation("Latin1_General_100_CI_AS");
        entity.Property(x => x.CityTown).HasColumnType("nvarchar(100)").HasMaxLength(100).IsRequired().UseCollation("Latin1_General_100_CI_AS");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("LandlordId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("LandlordId", "Id");
        entity.HasIndex("CityTown", "Area", "Id");
    }

    private static void ConfigureUnit(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Unit>();
        entity.ToTable("units", table =>
        {
            table.HasCheckConstraint("CK_units_Rent", "[DefaultRent] >= 0");
            table.HasCheckConstraint("CK_units_Bedrooms", "[Bedrooms] >= 1");
            table.HasCheckConstraint("CK_units_Bathrooms", "[Bathrooms] >= 1");
            table.HasCheckConstraint("CK_units_Size", "[Size] IS NULL OR [Size] > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.PropertyId).HasColumnType("bigint");
        entity.Property(x => x.UnitLabel).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
        entity.Property(x => x.DefaultRent).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.PropertyType).HasColumnType("nvarchar(100)").HasMaxLength(100).UseCollation("Latin1_General_100_CI_AS");
        entity.Property(x => x.Bedrooms).HasColumnType("int");
        entity.Property(x => x.Bathrooms).HasColumnType("int");
        entity.Property(x => x.Size).HasColumnType("int");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Property>().WithMany().HasForeignKey("PropertyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("PropertyId", "UnitLabel").IsUnique().IsClustered(false);
        entity.HasIndex("Bedrooms", "Bathrooms", "Id");
    }

    private static void ConfigureRentalListing(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<RentalListing>();
        entity.ToTable("rental_listings", table =>
        {
            table.HasCheckConstraint("CK_rental_listings_Status", "[Status] IN ('Draft','Published','Paused','Closed','Hidden')");
            table.HasCheckConstraint("CK_rental_listings_Availability", "[AvailabilityStatus] IN ('Available','Not Available') AND ([AvailabilityStatus] <> 'Available' OR [AvailableFrom] IS NOT NULL)");
            table.HasCheckConstraint("CK_rental_listings_Rent", "[AdvertisedRent] > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.UnitId).HasColumnType("bigint");
        entity.Property(x => x.Title).HasColumnType("nvarchar(200)").HasMaxLength(200).IsRequired();
        entity.Property(x => x.Description).HasColumnType("nvarchar(max)").IsRequired();
        entity.Property(x => x.AdvertisedRent).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.Status).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired().HasDefaultValue("Draft");
        entity.Property(x => x.AvailabilityStatus).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired().HasDefaultValue("Available");
        entity.Property(x => x.AvailableFrom).HasColumnType("date");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.PublishedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Unit>().WithMany().HasForeignKey("UnitId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("Status", "AvailabilityStatus", "AvailableFrom", "AdvertisedRent", "Id");
        entity.HasIndex("UnitId", "CreatedAt", "Id");
        entity.HasIndex("UnitId").HasDatabaseName("IX_rental_listings_UnitId_Filtered").HasFilter("[Status] = 'Published'").IsUnique();
    }

    private static void ConfigureListingAudience(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ListingAudience>();
        entity.ToTable("listing_audiences", table =>
        {
            table.HasCheckConstraint("CK_listing_audiences_Audience", "[Audience] IN ('Bachelor','Sub-let','Small Family','Large Family')");
        });
        entity.HasKey("ListingId", "Audience");
        entity.Property(x => x.ListingId).HasColumnType("bigint");
        entity.Property(x => x.Audience).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.HasOne<RentalListing>().WithMany().HasForeignKey("ListingId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("Audience", "ListingId");
    }

    private static void ConfigureListingImage(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ListingImage>();
        entity.ToTable("listing_images", table =>
        {
            table.HasCheckConstraint("CK_listing_images_Format", "[FileFormat] IN ('JPEG','PNG')");
            table.HasCheckConstraint("CK_listing_images_Size", "[FileSizeBytes] > 0 AND [FileSizeBytes] <= 4194304");
            table.HasCheckConstraint("CK_listing_images_Order", "[DisplayOrder] BETWEEN 1 AND 4");
            table.HasCheckConstraint("CK_listing_images_Caption", "[Caption] IS NULL OR LEN(LTRIM(RTRIM([Caption]))) > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.ListingId).HasColumnType("bigint");
        entity.Property(x => x.StorageKey).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired().UseCollation("Latin1_General_100_BIN2");
        entity.Property(x => x.FileFormat).HasColumnType("varchar(4)").HasMaxLength(4).IsRequired();
        entity.Property(x => x.FileSizeBytes).HasColumnType("bigint");
        entity.Property(x => x.DisplayOrder).HasColumnType("tinyint");
        entity.Property(x => x.Caption).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)").HasDefaultValueSql("SYSUTCDATETIME()");
        entity.HasOne<RentalListing>().WithMany().HasForeignKey("ListingId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("StorageKey").IsUnique().IsClustered(false);
        entity.HasIndex("ListingId", "DisplayOrder").IsUnique().IsClustered(false);
    }

    private static void ConfigureTenancy(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Tenancy>();
        entity.ToTable("tenancies", table =>
        {
            table.HasCheckConstraint("CK_tenancies_Status", "[Status] IN ('Pending','Active','Closed')");
            table.HasCheckConstraint("CK_tenancies_Dates", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
            table.HasCheckConstraint("CK_tenancies_Rent", "[AgreedRent] > 0");
            table.HasCheckConstraint("CK_tenancies_BillingDay", "[BillingDay] BETWEEN 1 AND 28");
            table.HasCheckConstraint("CK_tenancies_Closure", "([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] <> 'Closed' AND [ClosedAt] IS NULL)");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.UnitId).HasColumnType("bigint");
        entity.Property(x => x.TenantId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.StartDate).HasColumnType("date");
        entity.Property(x => x.EndDate).HasColumnType("date");
        entity.Property(x => x.AgreedRent).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.BillingDay).HasColumnType("tinyint");
        entity.Property(x => x.Status).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ClosedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Unit>().WithMany().HasForeignKey("UnitId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("TenantId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenantId", "Status", "Id");
        entity.HasIndex("UnitId", "Status", "Id");
        entity.HasIndex("UnitId").HasDatabaseName("IX_tenancies_UnitId_Filtered").HasFilter("[Status] = 'Active'").IsUnique();
    }

    private static void ConfigureTenancyAgreement(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TenancyAgreement>();
        entity.ToTable("tenancy_agreements", table =>
        {
            table.HasCheckConstraint("CK_tenancy_agreements_Text", "LEN(LTRIM(RTRIM([AgreementText]))) > 0");
            table.HasCheckConstraint("CK_tenancy_agreements_Parties", "[LandlordPartyId] <> [TenantPartyId]");
            table.HasCheckConstraint("CK_tenancy_agreements_Shape", "([Kind] = 'DueDateChange' AND [BillId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [ProposedDueDate] IS NOT NULL AND [ExpectedTenancyStatus] IS NULL) OR ([Kind] = 'Reopen' AND [BillId] IS NULL AND [PreviousDueDate] IS NULL AND [ProposedDueDate] IS NULL AND [ExpectedTenancyStatus] IS NOT NULL AND [ExpectedTenancyStatus] = 'Closed')");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.Kind).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.AgreementText).HasColumnType("nvarchar(2000)").HasMaxLength(2000).IsRequired();
        entity.Property(x => x.InitiatedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.LandlordPartyId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.TenantPartyId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.BillId).HasColumnType("bigint");
        entity.Property(x => x.PreviousDueDate).HasColumnType("date");
        entity.Property(x => x.ProposedDueDate).HasColumnType("date");
        entity.Property(x => x.ExpectedTenancyStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.AppliedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("BillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("InitiatedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("LandlordPartyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("TenantPartyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "CreatedAt", "Id");
    }

    private static void ConfigureAgreementAcceptance(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AgreementAcceptance>();
        entity.ToTable("agreement_acceptances");
        entity.HasKey("AgreementId", "ParticipantUserId").IsClustered(false);
        entity.Property(x => x.AgreementId).HasColumnType("bigint");
        entity.Property(x => x.ParticipantUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.AcceptedAt).HasColumnType("datetime2(7)");
        entity.HasOne<TenancyAgreement>().WithMany().HasForeignKey("AgreementId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ParticipantUserId").OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigureBill(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Bill>();
        entity.ToTable("bills", table =>
        {
            table.HasCheckConstraint("CK_bills_Month", "DAY([BillingMonth]) = 1");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.BillingMonth).HasColumnType("date");
        entity.Property(x => x.DueDate).HasColumnType("date");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "BillingMonth").IsUnique().IsClustered(false);
        entity.HasIndex("DueDate", "TenancyId", "Id");
    }

    private static void ConfigureBillItem(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<BillItem>();
        entity.ToTable("bill_items", table =>
        {
            table.HasCheckConstraint("CK_bill_items_Type", "[ChargeType] IN ('rent','electricity','water','service','other')");
            table.HasCheckConstraint("CK_bill_items_Amount", "[Amount] >= 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.BillId).HasColumnType("bigint");
        entity.Property(x => x.ChargeType).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.Description).HasColumnType("nvarchar(160)").HasMaxLength(160).IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.HasOne<Bill>().WithMany().HasForeignKey("BillId").OnDelete(DeleteBehavior.NoAction);
    }

    private static void ConfigurePaymentSubmission(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PaymentSubmission>();
        entity.ToTable("payment_submissions", table =>
        {
            table.HasCheckConstraint("CK_payment_submissions_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_payment_submissions_Method", "[Method] IN ('cash','bank','bkash','nagad','other')");
            table.HasCheckConstraint("CK_payment_submissions_Reviewer", "[ReviewedByUserId] IS NULL OR [ReviewedByUserId] <> [SubmittedByUserId]");
            table.HasCheckConstraint("CK_payment_submissions_Review", "([Status] = 'submitted' AND [ReviewedByUserId] IS NULL AND [ReviewedAt] IS NULL AND [ConfirmationNote] IS NULL AND [RejectionReason] IS NULL) OR ([Status] = 'confirmed' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [ConfirmationNote] IS NOT NULL AND LEN(LTRIM(RTRIM([ConfirmationNote]))) > 0 AND [RejectionReason] IS NULL) OR ([Status] = 'rejected' AND [ReviewedByUserId] IS NOT NULL AND [ReviewedAt] IS NOT NULL AND [RejectionReason] IS NOT NULL AND LEN(LTRIM(RTRIM([RejectionReason]))) > 0 AND [ConfirmationNote] IS NULL)");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.TargetBillId).HasColumnType("bigint");
        entity.Property(x => x.SubmittedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.PaymentDate).HasColumnType("date");
        entity.Property(x => x.Method).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.ReferenceNote).HasColumnType("nvarchar(120)").HasMaxLength(120);
        entity.Property(x => x.Status).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired().HasDefaultValue("submitted");
        entity.Property(x => x.ReviewedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450);
        entity.Property(x => x.ReviewedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ConfirmationNote).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.RejectionReason).HasColumnType("nvarchar(255)").HasMaxLength(255);
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("TargetBillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("SubmittedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ReviewedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "Status", "CreatedAt", "Id");
    }

    private static void ConfigurePaymentAllocation(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PaymentAllocation>();
        entity.ToTable("payment_allocations", table =>
        {
            table.HasCheckConstraint("CK_payment_allocations_Amount", "[Amount] > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.PaymentId).HasColumnType("bigint");
        entity.Property(x => x.BillId).HasColumnType("bigint");
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("PaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("BillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("PaymentId").IsUnique().IsClustered(false);
    }

    private static void ConfigureReceipt(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<Receipt>();
        entity.ToTable("receipts", table =>
        {
            table.HasCheckConstraint("CK_receipts_Amount", "[ConfirmedAmount] > 0");
            table.HasCheckConstraint("CK_receipts_Currency", "[Currency] = 'BDT'");
            table.HasCheckConstraint("CK_receipts_Method", "[PaymentMethod] IN ('cash','bank','bkash','nagad','other')");
            table.HasCheckConstraint("CK_receipts_Month", "DAY([BillingMonthSnapshot]) = 1");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.PaymentId).HasColumnType("bigint");
        entity.Property(x => x.ReceiptNumber).HasColumnType("nvarchar(32)").HasMaxLength(32).IsRequired().HasComputedColumnSql("CONVERT(nvarchar(32), N'RCP-' + CONVERT(nvarchar(20), [Id]))", stored: true);
        entity.Property(x => x.IssuedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ConfirmedAmount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.Currency).HasColumnType("char(3)").HasMaxLength(3).IsRequired();
        entity.Property(x => x.PaymentMethod).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.TenantNameSnapshot).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
        entity.Property(x => x.LandlordNameSnapshot).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
        entity.Property(x => x.PropertyNameSnapshot).HasColumnType("nvarchar(120)").HasMaxLength(120).IsRequired();
        entity.Property(x => x.UnitLabelSnapshot).HasColumnType("nvarchar(30)").HasMaxLength(30).IsRequired();
        entity.Property(x => x.BillDescriptionSnapshot).HasColumnType("nvarchar(max)").IsRequired();
        entity.Property(x => x.BillingMonthSnapshot).HasColumnType("date");
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("PaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("PaymentId").IsUnique().IsClustered(false);
        entity.HasIndex("ReceiptNumber").IsUnique().IsClustered(false);
    }

    private static void ConfigurePrepaidLedgerEntry(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<PrepaidLedgerEntry>();
        entity.ToTable("prepaid_ledger", table =>
        {
            table.HasCheckConstraint("CK_prepaid_ledger_Type", "[EntryType] IN ('received','applied','refunded')");
            table.HasCheckConstraint("CK_prepaid_ledger_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_prepaid_ledger_Bill", "[EntryType] <> 'applied' OR [BillId] IS NOT NULL");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.BillId).HasColumnType("bigint");
        entity.Property(x => x.EntryType).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.RecordedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Note).HasColumnType("nvarchar(255)").HasMaxLength(255);
        entity.Property(x => x.RecordedAt).HasColumnType("datetime2(7)");
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("BillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("RecordedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "RecordedAt", "Id");
    }

    private static void ConfigureDepositLedgerEntry(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<DepositLedgerEntry>();
        entity.ToTable("deposit_ledger", table =>
        {
            table.HasCheckConstraint("CK_deposit_ledger_Type", "[EntryType] IN ('received','refunded')");
            table.HasCheckConstraint("CK_deposit_ledger_Amount", "[Amount] > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.EntryType).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.Property(x => x.RecordedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Note).HasColumnType("nvarchar(255)").HasMaxLength(255);
        entity.Property(x => x.RecordedAt).HasColumnType("datetime2(7)");
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("RecordedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "RecordedAt", "Id");
    }

    private static void ConfigureMaintenanceRequest(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<MaintenanceRequest>();
        entity.ToTable("maintenance_requests", table =>
        {
            table.HasCheckConstraint("CK_maintenance_requests_Category", "[Category] IN ('plumbing','electricity','structure','other')");
            table.HasCheckConstraint("CK_maintenance_requests_Status", "[Status] IN ('open','in_progress','resolved')");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.OpenedByUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Category).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.Description).HasColumnType("nvarchar(max)").IsRequired();
        entity.Property(x => x.Status).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired().HasDefaultValue("open");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("OpenedByUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "Status", "Id");
    }

    private static void ConfigureMaintenanceUpdate(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<MaintenanceUpdate>();
        entity.ToTable("maintenance_updates", table =>
        {
            table.HasCheckConstraint("CK_maintenance_updates_Status", "[ToStatus] IN ('open','in_progress','resolved') AND ([FromStatus] IS NULL OR [FromStatus] IN ('open','in_progress','resolved'))");
            table.HasCheckConstraint("CK_maintenance_updates_Opening", "[FromStatus] IS NOT NULL OR [ToStatus] = 'open'");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.RequestId).HasColumnType("bigint");
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.FromStatus).HasColumnType("nvarchar(20)").HasMaxLength(20);
        entity.Property(x => x.ToStatus).HasColumnType("nvarchar(20)").HasMaxLength(20).IsRequired();
        entity.Property(x => x.Note).HasColumnType("nvarchar(255)").HasMaxLength(255);
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.HasOne<MaintenanceRequest>().WithMany().HasForeignKey("RequestId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("RequestId", "CreatedAt", "Id");
        entity.HasIndex("RequestId").HasDatabaseName("IX_maintenance_updates_RequestId_Filtered").HasFilter("[FromStatus] IS NULL").IsUnique();
    }

    private static void ConfigureListingInquiry(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ListingInquiry>();
        entity.ToTable("listing_inquiries", table =>
        {
            table.HasCheckConstraint("CK_listing_inquiries_Status", "[Status] IN ('Open','Closed')");
            table.HasCheckConstraint("CK_listing_inquiries_Closure", "([Status] = 'Closed' AND [ClosedAt] IS NOT NULL) OR ([Status] = 'Open' AND [ClosedAt] IS NULL)");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.ListingId).HasColumnType("bigint");
        entity.Property(x => x.TenantUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Status).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired().HasDefaultValue("Open");
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ClosedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.RowVersion).HasColumnType("rowversion").IsRowVersion();
        entity.HasOne<RentalListing>().WithMany().HasForeignKey("ListingId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("TenantUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("ListingId", "CreatedAt", "Id");
        entity.HasIndex("TenantUserId", "CreatedAt", "Id");
    }

    private static void ConfigureInquiryMessage(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<InquiryMessage>();
        entity.ToTable("inquiry_messages", table =>
        {
            table.HasCheckConstraint("CK_inquiry_messages_Body", "LEN(LTRIM(RTRIM([Body]))) > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.InquiryId).HasColumnType("bigint");
        entity.Property(x => x.SenderUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Body).HasColumnType("nvarchar(2000)").HasMaxLength(2000).IsRequired();
        entity.Property(x => x.SentAt).HasColumnType("datetime2(7)");
        entity.HasOne<ListingInquiry>().WithMany().HasForeignKey("InquiryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("SenderUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("InquiryId", "SentAt", "Id");
    }

    private static void ConfigureBillActivity(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<BillActivity>();
        entity.ToTable("bill_activity", table =>
        {
            table.HasCheckConstraint("CK_bill_activity_Event", "[EventType] IN ('Created','PaymentConfirmed','PaymentRejected','PaymentAllocated','PrepaidApplied','DueDateChanged')");
            table.HasCheckConstraint("CK_bill_activity_Shape", "([EventType] = 'Created' AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] IN ('PaymentConfirmed','PaymentRejected') AND [PaymentId] IS NOT NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PaymentAllocated' AND [AllocationId] IS NOT NULL AND [PrepaidEntryId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'PrepaidApplied' AND [PrepaidEntryId] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [AgreementId] IS NULL) OR ([EventType] = 'DueDateChanged' AND [AgreementId] IS NOT NULL AND [PreviousDueDate] IS NOT NULL AND [NewDueDate] IS NOT NULL AND [PaymentId] IS NULL AND [AllocationId] IS NULL AND [PrepaidEntryId] IS NULL)");
            table.HasCheckConstraint("CK_bill_activity_Dates", "[EventType] = 'DueDateChanged' OR ([PreviousDueDate] IS NULL AND [NewDueDate] IS NULL)");
            table.HasCheckConstraint("CK_bill_activity_Amount", "[Amount] IS NULL OR [Amount] >= 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.BillId).HasColumnType("bigint");
        entity.Property(x => x.PaymentId).HasColumnType("bigint");
        entity.Property(x => x.AllocationId).HasColumnType("bigint");
        entity.Property(x => x.PrepaidEntryId).HasColumnType("bigint");
        entity.Property(x => x.AgreementId).HasColumnType("bigint");
        entity.Property(x => x.PreviousDueDate).HasColumnType("date");
        entity.Property(x => x.NewDueDate).HasColumnType("date");
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("BillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("PaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentAllocation>().WithMany().HasForeignKey("AllocationId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PrepaidLedgerEntry>().WithMany().HasForeignKey("PrepaidEntryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<TenancyAgreement>().WithMany().HasForeignKey("AgreementId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("BillId", "OccurredAt", "Id");
    }

    private static void ConfigureTenancyActivity(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<TenancyActivity>();
        entity.ToTable("tenancy_activity", table =>
        {
            table.HasCheckConstraint("CK_tenancy_activity_Event", "[EventType] IN ('Created','Activated','Closed','PendingCancelled','Reopened')");
            table.HasCheckConstraint("CK_tenancy_activity_States", "[NewStatus] IS NOT NULL AND [NewStatus] IN ('Pending','Active','Closed') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Pending','Active','Closed'))");
            table.HasCheckConstraint("CK_tenancy_activity_Shape", "([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NULL) OR ([EventType] = 'Activated' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Active' AND [AgreementId] IS NULL) OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Active' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'PendingCancelled' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Pending' AND [NewStatus] = 'Closed' AND [AgreementId] IS NULL) OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] IN ('Pending','Active') AND [AgreementId] IS NOT NULL)");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.PreviousStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.AgreementId).HasColumnType("bigint");
        entity.Property(x => x.StartDate).HasColumnType("date");
        entity.Property(x => x.EndDate).HasColumnType("date");
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<TenancyAgreement>().WithMany().HasForeignKey("AgreementId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("TenancyId", "OccurredAt", "Id");
    }

    private static void ConfigureAccountLifecycleEvent(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<AccountLifecycleEvent>();
        entity.ToTable("account_lifecycle_history", table =>
        {
            table.HasCheckConstraint("CK_account_lifecycle_history_Event", "[EventType] IN ('Registered','CreatedByLandlord','DemoCreated','RoleAssigned','Approved','RoleChanged','Enabled','Disabled','BootstrapCreated','BootstrapApproved')");
            table.HasCheckConstraint("CK_account_lifecycle_history_Actor", "([EventType] IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NULL AND [OperatorIdentifier] IS NOT NULL AND LEN(LTRIM(RTRIM([OperatorIdentifier]))) > 0 AND LEN(LTRIM(RTRIM([Source]))) > 0) OR ([EventType] NOT IN ('BootstrapCreated','BootstrapApproved') AND [ActorUserId] IS NOT NULL)");
            table.HasCheckConstraint("CK_account_lifecycle_history_Reason", "[EventType] NOT IN ('RoleChanged','Enabled','Disabled') OR ([Reason] IS NOT NULL AND LEN(LTRIM(RTRIM([Reason]))) > 0)");
            table.HasCheckConstraint("CK_account_lifecycle_history_Role", "([PreviousRole] IS NULL OR [PreviousRole] IN ('admin','landlord','tenant')) AND ([NewRole] IS NULL OR [NewRole] IN ('admin','landlord','tenant'))");
            table.HasCheckConstraint("CK_account_lifecycle_history_Approval", "([PreviousApproval] IS NULL OR [PreviousApproval] IN ('PendingApproval','Approved')) AND ([NewApproval] IS NULL OR [NewApproval] IN ('PendingApproval','Approved'))");
            table.HasCheckConstraint("CK_account_lifecycle_history_RoleChange", "[EventType] <> 'RoleChanged' OR ([PreviousRole] IS NOT NULL AND [NewRole] IS NOT NULL AND [PreviousRole] IN ('landlord','tenant') AND [NewRole] IN ('landlord','tenant') AND [PreviousRole] <> [NewRole] AND [NewApproval] IS NOT NULL AND [NewApproval] = 'Approved')");
            table.HasCheckConstraint("CK_account_lifecycle_history_Enable", "[EventType] NOT IN ('Enabled','Disabled') OR ([PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([EventType] = 'Enabled' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1) OR ([EventType] = 'Disabled' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0)))");
            table.HasCheckConstraint("CK_account_lifecycle_history_Approved", "[EventType] NOT IN ('Approved','BootstrapApproved') OR ([NewApproval] IS NOT NULL AND [NewApproval] = 'Approved' AND [NewRole] IS NOT NULL)");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450);
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.AccountUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Source).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.OperatorIdentifier).HasColumnType("nvarchar(200)").HasMaxLength(200);
        entity.Property(x => x.PreviousRole).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewRole).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.PreviousApproval).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewApproval).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.PreviousEnabled).HasColumnType("bit");
        entity.Property(x => x.NewEnabled).HasColumnType("bit");
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("AccountUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("AccountUserId", "OccurredAt", "Id");
    }

    private static void ConfigureFinancialActivity(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<FinancialActivity>();
        entity.ToTable("financial_activity", table =>
        {
            table.HasCheckConstraint("CK_financial_activity_Event", "[EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected','AllocationCreated','PrepaidReceived','PrepaidApplied','PrepaidRefunded','DepositReceived','DepositRefunded')");
            table.HasCheckConstraint("CK_financial_activity_Source", "(CASE WHEN [PaymentId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [AllocationId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [PrepaidEntryId] IS NULL THEN 0 ELSE 1 END) + (CASE WHEN [DepositEntryId] IS NULL THEN 0 ELSE 1 END) = 1");
            table.HasCheckConstraint("CK_financial_activity_Shape", "([EventType] IN ('SubmissionCreated','SubmissionConfirmed','SubmissionRejected') AND [PaymentId] IS NOT NULL) OR ([EventType] = 'AllocationCreated' AND [AllocationId] IS NOT NULL) OR ([EventType] IN ('PrepaidReceived','PrepaidApplied','PrepaidRefunded') AND [PrepaidEntryId] IS NOT NULL) OR ([EventType] IN ('DepositReceived','DepositRefunded') AND [DepositEntryId] IS NOT NULL)");
            table.HasCheckConstraint("CK_financial_activity_Amount", "[Amount] IS NULL OR [Amount] > 0");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.PaymentId).HasColumnType("bigint");
        entity.Property(x => x.AllocationId).HasColumnType("bigint");
        entity.Property(x => x.PrepaidEntryId).HasColumnType("bigint");
        entity.Property(x => x.DepositEntryId).HasColumnType("bigint");
        entity.Property(x => x.Amount).HasColumnType("decimal(12,2)").HasPrecision(12, 2);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("PaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentAllocation>().WithMany().HasForeignKey("AllocationId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PrepaidLedgerEntry>().WithMany().HasForeignKey("PrepaidEntryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<DepositLedgerEntry>().WithMany().HasForeignKey("DepositEntryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("PaymentId", "OccurredAt", "Id");
        entity.HasIndex("AllocationId", "OccurredAt", "Id");
        entity.HasIndex("PrepaidEntryId", "OccurredAt", "Id");
        entity.HasIndex("DepositEntryId", "OccurredAt", "Id");
    }

    private static void ConfigureListingActivity(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ListingActivity>();
        entity.ToTable("listing_activity", table =>
        {
            table.HasCheckConstraint("CK_listing_activity_Event", "[EventType] IN ('Created','Published','Paused','Closed')");
            table.HasCheckConstraint("CK_listing_activity_States", "[NewStatus] IS NOT NULL AND [NewStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND ([PreviousStatus] IS NULL OR [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden'))");
            table.HasCheckConstraint("CK_listing_activity_Shape", "([EventType] = 'Created' AND [PreviousStatus] IS NULL) OR ([EventType] = 'Published' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Published') OR ([EventType] = 'Paused' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Paused') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [NewStatus] = 'Closed')");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.ListingId).HasColumnType("bigint");
        entity.Property(x => x.PreviousStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<RentalListing>().WithMany().HasForeignKey("ListingId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("ListingId", "OccurredAt", "Id");
    }

    private static void ConfigureInquiryActivity(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<InquiryActivity>();
        entity.ToTable("inquiry_activity", table =>
        {
            table.HasCheckConstraint("CK_inquiry_activity_Event", "[EventType] IN ('Created','Closed','Reopened')");
            table.HasCheckConstraint("CK_inquiry_activity_Shape", "[NewStatus] IS NOT NULL AND (([EventType] = 'Created' AND [PreviousStatus] IS NULL AND [NewStatus] = 'Open') OR ([EventType] = 'Closed' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Open' AND [NewStatus] = 'Closed') OR ([EventType] = 'Reopened' AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] = 'Closed' AND [NewStatus] = 'Open'))");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.EventType).HasColumnType("nvarchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500);
        entity.Property(x => x.InquiryId).HasColumnType("bigint");
        entity.Property(x => x.PreviousStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ListingInquiry>().WithMany().HasForeignKey("InquiryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("InquiryId", "OccurredAt", "Id");
    }

    private static void ConfigureModerationEvent(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<ModerationEvent>();
        entity.ToTable("moderation_history", table =>
        {
            table.HasCheckConstraint("CK_moderation_history_Reason", "LEN(LTRIM(RTRIM([Reason]))) > 0");
            table.HasCheckConstraint("CK_moderation_history_Shape", "([ListingId] IS NOT NULL AND [AccountUserId] IS NULL AND [PreviousStatus] IS NOT NULL AND [PreviousStatus] IN ('Draft','Published','Paused','Closed','Hidden') AND [NewStatus] IS NOT NULL AND [PreviousEnabled] IS NULL AND [NewEnabled] IS NULL AND (([Action] = 'Hide' AND [NewStatus] = 'Hidden') OR ([Action] = 'Restore' AND [PreviousStatus] = 'Hidden' AND [NewStatus] = 'Paused'))) OR ([ListingId] IS NULL AND [AccountUserId] IS NOT NULL AND [PreviousStatus] IS NULL AND [NewStatus] IS NULL AND [PreviousEnabled] IS NOT NULL AND [NewEnabled] IS NOT NULL AND (([Action] = 'Disable' AND [PreviousEnabled] = 1 AND [NewEnabled] = 0) OR ([Action] = 'Enable' AND [PreviousEnabled] = 0 AND [NewEnabled] = 1)))");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.ListingId).HasColumnType("bigint");
        entity.Property(x => x.AccountUserId).HasColumnType("nvarchar(450)").HasMaxLength(450);
        entity.Property(x => x.ModeratorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Action).HasColumnType("nvarchar(24)").HasMaxLength(24).IsRequired();
        entity.Property(x => x.Reason).HasColumnType("nvarchar(500)").HasMaxLength(500).IsRequired();
        entity.Property(x => x.PreviousStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.NewStatus).HasColumnType("nvarchar(24)").HasMaxLength(24);
        entity.Property(x => x.PreviousEnabled).HasColumnType("bit");
        entity.Property(x => x.NewEnabled).HasColumnType("bit");
        entity.Property(x => x.OccurredAt).HasColumnType("datetime2(7)");
        entity.HasOne<RentalListing>().WithMany().HasForeignKey("ListingId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("AccountUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ModeratorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("ListingId", "OccurredAt", "Id");
        entity.HasIndex("AccountUserId", "OccurredAt", "Id");
    }

    private static void ConfigureFinancialCommandResult(ModelBuilder modelBuilder)
    {
        var entity = modelBuilder.Entity<FinancialCommandResult>();
        entity.ToTable("financial_command_results", table =>
        {
            table.HasCheckConstraint("CK_financial_command_results_Operation", "[Operation] IN ('ConfirmPayment','RejectPayment','ReceivePrepaid','ApplyPrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit')");
            table.HasCheckConstraint("CK_financial_command_results_Request", "([Operation] IN ('ConfirmPayment','RejectPayment') AND [RequestPaymentId] IS NOT NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] = 'ApplyPrepaid' AND [RequestPaymentId] IS NULL AND [RequestBillId] IS NOT NULL) OR ([Operation] IN ('ReceivePrepaid','RefundPrepaid','ReceiveDeposit','RefundDeposit') AND [RequestPaymentId] IS NULL AND ([Operation] IN ('ReceivePrepaid','RefundPrepaid') OR [RequestBillId] IS NULL))");
            table.HasCheckConstraint("CK_financial_command_results_State", "([ProcessingStatus] = 'Processing' AND [ProcessedAt] IS NULL AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([ProcessingStatus] = 'Succeeded' AND [ProcessedAt] IS NOT NULL AND (([Operation] IN ('ConfirmPayment','RejectPayment') AND [ResultPaymentId] IS NOT NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceivePrepaid','ApplyPrepaid','RefundPrepaid') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NOT NULL AND [ResultDepositEntryId] IS NULL) OR ([Operation] IN ('ReceiveDeposit','RefundDeposit') AND [ResultPaymentId] IS NULL AND [ResultPrepaidEntryId] IS NULL AND [ResultDepositEntryId] IS NOT NULL)))");
        });
        entity.HasKey("Id");
        entity.Property(x => x.Id).HasColumnType("bigint").UseIdentityColumn();
        entity.Property(x => x.ActorUserId).HasColumnType("nvarchar(450)").HasMaxLength(450).IsRequired();
        entity.Property(x => x.Operation).HasColumnType("varchar(48)").HasMaxLength(48).IsRequired();
        entity.Property(x => x.IdempotencyKey).HasColumnType("uniqueidentifier");
        entity.Property(x => x.TenancyId).HasColumnType("bigint");
        entity.Property(x => x.RequestPaymentId).HasColumnType("bigint");
        entity.Property(x => x.RequestBillId).HasColumnType("bigint");
        entity.Property(x => x.RequestFingerprint).HasColumnType("binary(32)").HasMaxLength(32);
        entity.Property(x => x.ProcessingStatus).HasColumnType("varchar(16)").HasMaxLength(16).IsRequired();
        entity.Property(x => x.CreatedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ProcessedAt).HasColumnType("datetime2(7)");
        entity.Property(x => x.ResultPaymentId).HasColumnType("bigint");
        entity.Property(x => x.ResultPrepaidEntryId).HasColumnType("bigint");
        entity.Property(x => x.ResultDepositEntryId).HasColumnType("bigint");
        entity.HasOne<ApplicationUser>().WithMany().HasForeignKey("ActorUserId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Tenancy>().WithMany().HasForeignKey("TenancyId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("RequestPaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<Bill>().WithMany().HasForeignKey("RequestBillId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PaymentSubmission>().WithMany().HasForeignKey("ResultPaymentId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<PrepaidLedgerEntry>().WithMany().HasForeignKey("ResultPrepaidEntryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasOne<DepositLedgerEntry>().WithMany().HasForeignKey("ResultDepositEntryId").OnDelete(DeleteBehavior.NoAction);
        entity.HasIndex("ActorUserId", "Operation", "IdempotencyKey").IsUnique().IsClustered(false);
    }
}

