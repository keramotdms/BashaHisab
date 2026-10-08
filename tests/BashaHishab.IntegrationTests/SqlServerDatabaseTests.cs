using System.Data.Common;
using System.Globalization;
using BashaHishab.Domain.Billing;
using BashaHishab.Domain.Marketplace;
using BashaHishab.Domain.Payments;
using BashaHishab.Domain.PropertyUnits;
using BashaHishab.Domain.Tenancies;
using BashaHishab.Infrastructure.Identity;
using BashaHishab.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage;

namespace BashaHishab.IntegrationTests;

// Opt-in: requires an already migrated, explicitly designated development database.
public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BASHAHISHAB_SQL_VERIFICATION_CONNECTION")))
        {
            Skip = "Configure BASHAHISHAB_SQL_VERIFICATION_CONNECTION for real SQL Server verification.";
        }
    }
}

public sealed class SqlServerDatabaseTests
{
    private static BashaHishabDbContext CreateContext() => new(
        new DbContextOptionsBuilder<BashaHishabDbContext>()
            .UseSqlServer(Environment.GetEnvironmentVariable("BASHAHISHAB_SQL_VERIFICATION_CONNECTION")
                ?? throw new InvalidOperationException("A development SQL verification target is required."))
            .Options);

    [SqlServerFact]
    public async Task AppliedMigrationAndLiveCatalogMatchTheDocumentedModel()
    {
        await using var context = CreateContext();
        Assert.Equal(context.Database.GetMigrations(), await context.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        await context.Database.OpenConnectionAsync();
        var model = context.GetService<IDesignTimeModel>().Model;
        foreach (var entity in model.GetEntityTypes())
        {
            var table = $"{entity.GetSchema()}.{entity.GetTableName()}";
            Assert.Equal(1, await Scalar(context, "SELECT COUNT(*) FROM sys.tables WHERE object_id = OBJECT_ID(@table)", table));
            Assert.Equal(entity.GetProperties().Count(), await Scalar(context,
                "SELECT COUNT(*) FROM sys.columns WHERE object_id = OBJECT_ID(@table)", table));
            Assert.Equal(entity.GetForeignKeys().Count(), await Scalar(context,
                "SELECT COUNT(*) FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(@table) AND is_disabled = 0 AND is_not_trusted = 0", table));
            Assert.Equal(entity.GetCheckConstraints().Count(), await Scalar(context,
                "SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id = OBJECT_ID(@table) AND is_disabled = 0 AND is_not_trusted = 0", table));
            var expectedIndexes = entity.GetIndexes().Select(x => x.GetDatabaseName()!)
                .Concat(entity.GetKeys().Select(x => x.GetName()!)).Order().ToArray();
            await using var command = Command(context,
                "SELECT name FROM sys.indexes WHERE object_id = OBJECT_ID(@table) AND name IS NOT NULL", table);
            await using var reader = await command.ExecuteReaderAsync();
            var actualIndexes = new List<string>();
            while (await reader.ReadAsync())
            {
                actualIndexes.Add(reader.GetString(0));
            }

            Assert.Equal(expectedIndexes, actualIndexes.Order());
        }

        await context.Database.CloseConnectionAsync();
    }

    [SqlServerFact]
    public async Task LiveForeignKeysChecksUniquenessAndComputedReceiptRejectInvalidWrites()
    {
        await using var context = CreateContext();
        await context.Database.OpenConnectionAsync();
        await using var transaction = await context.Database.BeginTransactionAsync();
        try
        {
            var nonce = Guid.NewGuid().ToString("N");
            var landlord = User(nonce + "L", "landlord", "+" + Random.Shared.NextInt64(100000000000, 999999999999));
            var tenant = User(nonce + "T", "tenant", "+" + Random.Shared.NextInt64(100000000000, 999999999999));
            context.AddRange(landlord, tenant);
            await context.SaveChangesAsync();
            var property = new Property
            {
                LandlordId = landlord.Id,
                Name = "SQL verification only",
                Address = "Test address",
                Area = "Test area",
                CityTown = "Test city",
                CreatedAt = DateTime.UtcNow
            };
            context.Add(property);
            await context.SaveChangesAsync();
            var unit = new Unit
            {
                PropertyId = property.Id,
                UnitLabel = nonce[..20],
                DefaultRent = 500,
                Bedrooms = 1,
                Bathrooms = 1,
                CreatedAt = DateTime.UtcNow
            };
            context.Add(unit);
            await context.SaveChangesAsync();
            var tenancy = new Tenancy
            {
                UnitId = unit.Id,
                TenantId = tenant.Id,
                StartDate = new DateOnly(2026, 10, 1),
                AgreedRent = 500,
                BillingDay = 1,
                Status = "Active",
                CreatedAt = DateTime.UtcNow
            };
            var listing = new RentalListing
            {
                UnitId = unit.Id,
                Title = "Constraint fixture",
                Description = "Database-only fixture",
                AdvertisedRent = 500,
                Status = "Draft",
                AvailabilityStatus = "Available",
                AvailableFrom = new DateOnly(2026, 10, 1),
                CreatedAt = DateTime.UtcNow
            };
            context.AddRange(tenancy, listing);
            await context.SaveChangesAsync();
            var bill = new Bill
            {
                TenancyId = tenancy.Id,
                BillingMonth = new DateOnly(2026, 10, 1),
                DueDate = new DateOnly(2026, 10, 10),
                CreatedAt = DateTime.UtcNow
            };
            context.Add(bill);
            await context.SaveChangesAsync();
            var payment = new PaymentSubmission
            {
                TenancyId = tenancy.Id,
                TargetBillId = bill.Id,
                SubmittedByUserId = tenant.Id,
                Amount = 200,
                PaymentDate = new DateOnly(2026, 10, 4),
                Method = "cash",
                Status = "submitted",
                CreatedAt = DateTime.UtcNow
            };
            context.Add(payment);
            await context.SaveChangesAsync();

            await Reject(context, "UPDATE dbo.units SET Bedrooms = 0 WHERE Id = @id", unit.Id, 547);
            await Reject(context, "UPDATE dbo.units SET Size = 0 WHERE Id = @id", unit.Id, 547);
            await Reject(context, "UPDATE dbo.bills SET TenancyId = -1 WHERE Id = @id", bill.Id, 547);
            await Reject(context, "UPDATE dbo.payment_submissions SET TargetBillId = -1 WHERE Id = @id", payment.Id, 547);
            await Reject(context, "UPDATE dbo.payment_submissions SET Status = 'confirmed' WHERE Id = @id", payment.Id, 547);
            await Reject(context, "UPDATE dbo.rental_listings SET AvailableFrom = NULL WHERE Id = @id", listing.Id, 547);
            await Reject(context,
                "INSERT dbo.tenancies (UnitId,TenantId,StartDate,AgreedRent,BillingDay,Status,CreatedAt) SELECT UnitId,TenantId,StartDate,AgreedRent,BillingDay,Status,CreatedAt FROM dbo.tenancies WHERE Id = @id",
                tenancy.Id, 2601, 2627);
            await Reject(context,
                "INSERT dbo.bills (TenancyId,BillingMonth,DueDate,CreatedAt) SELECT TenancyId,BillingMonth,DueDate,CreatedAt FROM dbo.bills WHERE Id = @id",
                bill.Id, 2601, 2627);

            var image = new ListingImage
            {
                ListingId = listing.Id,
                StorageKey = nonce + ".png",
                FileFormat = "PNG",
                FileSizeBytes = 1,
                DisplayOrder = 1
            };
            context.Add(image);
            await context.SaveChangesAsync();
            await Reject(context, "UPDATE dbo.listing_images SET DisplayOrder = 5 WHERE Id = @id", image.Id, 547);
            await Reject(context, "UPDATE dbo.listing_images SET FileSizeBytes = 4194305 WHERE Id = @id", image.Id, 547);
            await Reject(context,
                "INSERT dbo.listing_images (ListingId,StorageKey,FileFormat,FileSizeBytes,DisplayOrder) SELECT ListingId,StorageKey + '.other',FileFormat,FileSizeBytes,DisplayOrder FROM dbo.listing_images WHERE Id = @id",
                image.Id, 2601, 2627);

            // Test persistence constraints only; this is not the product confirmation service.
            payment.Status = "confirmed";
            payment.ReviewedByUserId = landlord.Id;
            payment.ReviewedAt = DateTime.UtcNow;
            payment.ConfirmationNote = "Schema verification";
            context.Add(new PaymentAllocation { PaymentId = payment.Id, BillId = bill.Id, Amount = 200 });
            var receipt = new Receipt
            {
                PaymentId = payment.Id,
                IssuedAt = payment.ReviewedAt.Value,
                ConfirmedAmount = 200,
                Currency = "BDT",
                PaymentMethod = "cash",
                TenantNameSnapshot = tenant.FullName,
                LandlordNameSnapshot = landlord.FullName,
                PropertyNameSnapshot = property.Name,
                UnitLabelSnapshot = unit.UnitLabel,
                BillDescriptionSnapshot = "Rent",
                BillingMonthSnapshot = bill.BillingMonth
            };
            context.Add(receipt);
            await context.SaveChangesAsync();
            Assert.Equal($"RCP-{receipt.Id}", receipt.ReceiptNumber);
            await Reject(context, "UPDATE dbo.payment_submissions SET ReviewedByUserId = SubmittedByUserId WHERE Id = @id", payment.Id, 547);
            await Reject(context,
                "INSERT dbo.payment_allocations (PaymentId,BillId,Amount) SELECT PaymentId,BillId,Amount FROM dbo.payment_allocations WHERE PaymentId = @id",
                payment.Id, 2601, 2627);
            await Reject(context, "UPDATE dbo.payment_allocations SET Amount = 0 WHERE PaymentId = @id", payment.Id, 547);
        }
        finally
        {
            // Preserve the development database: no fictional account or financial row survives.
            await transaction.RollbackAsync();
        }
    }

    private static ApplicationUser User(string id, string role, string phone) => new()
    {
        Id = id,
        UserName = id,
        NormalizedUserName = id.ToUpperInvariant(),
        PhoneNumber = phone,
        FullName = "SQL verification fixture",
        PrimaryRole = role,
        ApprovalStatus = "Approved",
        IsEnabled = true,
        CreatedAt = DateTime.UtcNow
    };

    private static DbCommand Command(BashaHishabDbContext context, string sql, string table)
    {
        var command = context.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@table";
        parameter.Value = table;
        command.Parameters.Add(parameter);
        return command;
    }

    private static async Task<int> Scalar(BashaHishabDbContext context, string sql, string table)
    {
        await using var command = Command(context, sql, table);
        return Convert.ToInt32(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    private static async Task Reject(BashaHishabDbContext context, string sql, long id, params int[] expected)
    {
        await using var command = context.Database.GetDbConnection().CreateCommand();
        command.Transaction = context.Database.CurrentTransaction!.GetDbTransaction();
        command.CommandText = sql;
        command.Parameters.Add(new SqlParameter("@id", id));
        var error = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync());
        Assert.Contains(error.Number, expected);
    }
}
