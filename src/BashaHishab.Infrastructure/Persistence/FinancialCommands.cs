using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using BashaHishab.Application.Common;
using BashaHishab.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace BashaHishab.Infrastructure.Persistence;

// Called only after locking the command's tenancy. Successful identities and effects share one transaction.
public sealed class FinancialCommands(BashaHishabDbContext database, TenancyScope scope)
{
    public static byte[] Fingerprint<T>(T semanticRequest)
    {
        using var document = JsonDocument.Parse(JsonSerializer.SerializeToUtf8Bytes(semanticRequest));
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream)) WriteCanonical(document.RootElement, writer);
        return SHA256.HashData(stream.ToArray());
    }
    private static void WriteCanonical(JsonElement element, Utf8JsonWriter writer)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject().OrderBy(p => p.Name, StringComparer.Ordinal))
                { writer.WritePropertyName(property.Name); WriteCanonical(property.Value, writer); }
                writer.WriteEndObject();
                break;
            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray()) WriteCanonical(item, writer);
                writer.WriteEndArray();
                break;
            case JsonValueKind.Number:
                var amount = element.GetDecimal();
                writer.WriteRawValue(amount.ToString("G29", CultureInfo.InvariantCulture));
                break;
            default: element.WriteTo(writer); break;
        }
    }
    public async Task<FinancialCommandResult?> FindAsync(string actor, string operation, Guid key, CancellationToken token) =>
        await database.Set<FinancialCommandResult>().FromSqlInterpolated($"SELECT * FROM dbo.financial_command_results WITH (UPDLOCK,HOLDLOCK) WHERE ActorUserId={actor} AND Operation={operation} AND IdempotencyKey={key}").SingleOrDefaultAsync(token);
    public static ValidationResult Match(FinancialCommandResult existing, byte[] fingerprint) =>
        existing.RequestFingerprint.SequenceEqual(fingerprint) ? new([]) : ModuleRules.Error("IdempotencyKey", "reused", "This command key was already used with different input.", ValidationIssueKind.BusinessRule);
    public void Complete(string actor, string operation, Guid key, byte[] fingerprint, long tenancy, long? bill,
        long? payment = null, long? prepaid = null, long? deposit = null)
    {
        database.Add(new FinancialCommandResult
        {
            ActorUserId = actor,
            Operation = operation,
            IdempotencyKey = key,
            TenancyId = tenancy,
            RequestBillId = bill,
            RequestPaymentId = payment,
            RequestFingerprint = fingerprint,
            ProcessingStatus = "Succeeded",
            CreatedAt = scope.Now,
            ProcessedAt = scope.Now,
            ResultPaymentId = payment,
            ResultPrepaidEntryId = prepaid,
            ResultDepositEntryId = deposit
        });
    }
}
