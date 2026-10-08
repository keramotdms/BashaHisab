using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace BashaHishab.IntegrationTests;

// Offline model/SQL checks. These do not claim SQL Server execution or service enforcement.
public sealed class DatabaseSchemaTests
{
    private static BashaHishabDbContext CreateContext() => new(
        new DbContextOptionsBuilder<BashaHishabDbContext>()
            .UseSqlServer("Server=localhost;Database=SchemaInspection;Integrated Security=True;Encrypt=True")
            .Options);

    [Fact]
    public void SchemaContainsOnlyDocumentedP0TablesAndNoSeeds()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        string[] expected =
        [
            "AspNetUsers", "AspNetUserClaims", "AspNetUserLogins", "AspNetUserTokens",
            "properties", "units", "rental_listings", "listing_audiences", "listing_images",
            "tenancies", "tenancy_agreements", "agreement_acceptances", "bills", "bill_items",
            "payment_submissions", "payment_allocations", "receipts", "prepaid_ledger",
            "deposit_ledger", "maintenance_requests", "maintenance_updates", "listing_inquiries",
            "inquiry_messages", "bill_activity", "tenancy_activity", "account_lifecycle_history",
            "financial_activity", "listing_activity", "inquiry_activity", "moderation_history",
            "financial_command_results"
        ];

        Assert.Equal(expected.Order(), model.GetEntityTypes().Select(x => x.GetTableName()!).Order());
        Assert.All(model.GetEntityTypes(), entity => Assert.Empty(entity.GetSeedData()));
        Assert.All(model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()), fk =>
            Assert.Equal(DeleteBehavior.NoAction, fk.DeleteBehavior));
    }

    [Fact]
    public void IdentityHasOneRoleSourceMatchingStringReferencesAndSafeTokenKey()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var user = model.FindEntityType(typeof(ApplicationUser))!;
        Assert.Equal(typeof(string), user.FindPrimaryKey()!.Properties.Single().ClrType);
        Assert.True(user.GetIndexes().Single(x => x.Properties.Count == 1 && x.Properties[0].Name == "NormalizedEmail").IsUnique);
        Assert.True(user.GetIndexes().Single(x => x.Properties.Count == 1 && x.Properties[0].Name == "PhoneNumber").IsUnique);
        Assert.False(user.FindProperty("PhoneNumber")!.IsNullable);
        Assert.True(user.FindProperty("Email")!.IsNullable);
        foreach (var fk in model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()).Where(x => x.PrincipalEntityType == user))
        {
            var property = Assert.Single(fk.Properties);
            Assert.Equal(typeof(string), property.ClrType);
            Assert.Equal(450, property.GetMaxLength());
        }

        var token = model.FindEntityType(typeof(IdentityUserToken<string>))!;
        Assert.False(token.FindPrimaryKey()!.IsClustered());
        Assert.Equal(128, token.FindProperty("LoginProvider")!.GetMaxLength());
        Assert.Equal(128, token.FindProperty("Name")!.GetMaxLength());
    }

    [Fact]
    public void OccupancyAndPublishedUniquenessDoNotProhibitPendingOrHistoricalOverlap()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var tenancy = model.FindEntityType(typeof(Tenancy))!;
        var listing = model.FindEntityType(typeof(RentalListing))!;
        Assert.Equal("[Status] = 'Active'", Assert.Single(tenancy.GetIndexes(), x => x.IsUnique).GetFilter());
        Assert.Equal("[Status] = 'Published'", Assert.Single(listing.GetIndexes(), x => x.IsUnique).GetFilter());
        Assert.DoesNotContain(tenancy.GetCheckConstraints(), x => x.Sql.Contains("overlap", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(model.FindEntityType(typeof(BashaHishab.Domain.Inquiries.ListingInquiry))!.GetIndexes(), x => x.IsUnique);
    }

    [Fact]
    public void ClaimTargetReviewAndReceiptStructurePreserveConfirmedIntent()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var payment = model.FindEntityType(typeof(PaymentSubmission))!;
        Assert.False(payment.FindProperty("TargetBillId")!.IsNullable);
        var check = payment.GetCheckConstraints().Single(x => x.Name?.EndsWith("_Review", StringComparison.Ordinal) == true).Sql;
        Assert.Contains("[ConfirmationNote] IS NOT NULL", check);
        Assert.Contains("[RejectionReason] IS NOT NULL", check);
        Assert.Contains("[ReviewedAt] IS NOT NULL", check);
        Assert.Equal(500, payment.FindProperty("ConfirmationNote")!.GetMaxLength());
        var allocation = model.FindEntityType(typeof(PaymentAllocation))!;
        Assert.True(allocation.GetIndexes().Single(x => x.Properties.Count == 1 && x.Properties[0].Name == "PaymentId").IsUnique);
        var receipt = model.FindEntityType(typeof(Receipt))!;
        Assert.True(receipt.GetIndexes().Single(x => x.Properties.Count == 1 && x.Properties[0].Name == "PaymentId").IsUnique);
        Assert.True(receipt.FindProperty("ReceiptNumber")!.GetIsStored());
        Assert.Contains("RCP-", receipt.FindProperty("ReceiptNumber")!.GetComputedColumnSql()!);
        Assert.Equal(6, receipt.GetProperties().Count(x => x.Name.EndsWith("Snapshot", StringComparison.Ordinal)));
    }

    [Fact]
    public void ImagesHaveDatabaseBoundedSlotsAndExactApprovedFacets()
    {
        using var context = CreateContext();
        var image = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(ListingImage))!;
        Assert.Equal("bigint", image.FindProperty("FileSizeBytes")!.GetColumnType());
        Assert.Equal("tinyint", image.FindProperty("DisplayOrder")!.GetColumnType());
        Assert.Equal("varchar(4)", image.FindProperty("FileFormat")!.GetColumnType());
        Assert.Equal(500, image.FindProperty("StorageKey")!.GetMaxLength());
        Assert.Equal("SYSUTCDATETIME()", image.FindProperty("CreatedAt")!.GetDefaultValueSql());
        Assert.Contains(image.GetCheckConstraints(), x => x.Sql.Contains("4194304", StringComparison.Ordinal));
        Assert.Contains(image.GetCheckConstraints(), x => x.Sql.Contains("BETWEEN 1 AND 4", StringComparison.Ordinal));
        Assert.Contains(image.GetIndexes(), x => x.IsUnique && x.Properties.Select(p => p.Name).SequenceEqual(["ListingId", "DisplayOrder"]));
    }

    [Fact]
    public void FinancialHistoryAndIdempotencyUseTypedReferencesAndPersistentUniqueIdentity()
    {
        using var context = CreateContext();
        var model = context.GetService<IDesignTimeModel>().Model;
        var command = model.FindEntityType(typeof(FinancialCommandResult))!;
        Assert.Contains(command.GetIndexes(), x => x.IsUnique &&
            x.Properties.Select(p => p.Name).SequenceEqual(["ActorUserId", "Operation", "IdempotencyKey"]));
        Assert.Equal(typeof(Guid), command.FindProperty("IdempotencyKey")!.ClrType);
        Assert.Equal("binary(32)", command.FindProperty("RequestFingerprint")!.GetColumnType());
        var history = model.FindEntityType(typeof(FinancialActivity))!;
        Assert.Contains(history.GetCheckConstraints(), x => (x.Name?.EndsWith("_Source", StringComparison.Ordinal) == true) && x.Sql.Contains(" = 1", StringComparison.Ordinal));
        Assert.Equal(5, history.GetForeignKeys().Count());
    }

    [Fact]
    public void InitialMigrationMatchesModelAndGeneratesForwardAndRollbackSqlOffline()
    {
        using var context = CreateContext();
        Assert.False(context.Database.HasPendingModelChanges());
        var assembly = context.GetService<IMigrationsAssembly>();
        var pair = Assert.Single(assembly.Migrations);
        var migration = assembly.CreateMigration(pair.Value, context.Database.ProviderName!);
        Assert.Equal(31, migration.UpOperations.OfType<CreateTableOperation>().Count());
        Assert.Equal(31, migration.DownOperations.OfType<DropTableOperation>().Count());
        Assert.DoesNotContain(migration.UpOperations, x => x is InsertDataOperation or SqlOperation);
        var migrator = context.GetService<IMigrator>();
        var forward = migrator.GenerateScript();
        Assert.Contains("CREATE TABLE [dbo].[payment_submissions]", forward);
        Assert.Contains("CREATE UNIQUE INDEX", forward);
        Assert.Contains("PERSISTED", forward);
        var rollback = migrator.GenerateScript(pair.Key, "0");
        Assert.Contains("DROP TABLE [dbo].[receipts]", rollback);
    }
}
