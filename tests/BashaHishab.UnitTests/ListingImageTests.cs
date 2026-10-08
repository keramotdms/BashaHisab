using BashaHishab.Application.Common;
using BashaHishab.Application.Marketplace;
using BashaHishab.Domain.Accounts;
using BashaHishab.Domain.Marketplace;

namespace BashaHishab.UnitTests;

public sealed class ListingImageTests
{
    private static readonly BusinessActor Owner = new("owner", AccountRole.Landlord, AccountApproval.Approved, true);
    private readonly ImageValidationService validation = new();
    private static ImageValidationContext Context(int count = 0, bool replacement = false) => new(1, "owner", count, ImageFormat.Png, replacement);

    [Theory]
    [InlineData(1, true)]
    [InlineData(4194304, true)]
    [InlineData(4194305, false)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void ExactMaximumHasNoTwoMegabyteMinimum(long size, bool valid) =>
        Assert.Equal(valid, validation.ValidateMetadata(new(1, null, size), Context(), Owner).IsValid);

    [Theory]
    [InlineData(3, false, true)]
    [InlineData(4, false, false)]
    [InlineData(4, true, true)]
    [InlineData(0, true, false)]
    [InlineData(5, true, false)]
    public void CountAllowsReplacementButNeverFifthImage(int count, bool replacement, bool valid) =>
        Assert.Equal(valid, validation.ValidateMetadata(new(1, null, 10), Context(count, replacement), Owner).IsValid);

    [Theory]
    [InlineData(AccountRole.Tenant, AccountApproval.Approved, true, "owner")]
    [InlineData(AccountRole.Admin, AccountApproval.Approved, true, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.PendingApproval, true, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, false, "owner")]
    [InlineData(AccountRole.Landlord, AccountApproval.Approved, true, "other")]
    public void OwnershipAndCurrentAccountStateAreRequired(AccountRole role, AccountApproval approval, bool enabled, string id)
    {
        var actor = new BusinessActor(id, role, approval, enabled);
        Assert.False(validation.ValidateMetadata(new(1, null, 10), Context(), actor).IsValid);
        Assert.False(validation.ValidateOrder(new(1, [2]), new(1, "owner", [2]), actor).IsValid);
    }

    [Fact]
    public void CaptionBoundsAndBlankNormalizationMatchSchema()
    {
        Assert.True(validation.ValidateMetadata(new(1, new string('a', 500), 10), Context(), Owner).IsValid);
        Assert.False(validation.ValidateMetadata(new(1, new string('a', 501), 10), Context(), Owner).IsValid);
        Assert.Null(validation.NormalizeCaption(" \t "));
        Assert.Equal("  View  ", validation.NormalizeCaption("  View  "));
        Assert.False(validation.ValidateMetadata(new(1, null, 10), Context() with { DecodedFormat = null }, Owner).IsValid);
        Assert.False(validation.ValidateMetadata(new(1, null, 10), Context() with { ListingId = 2 }, Owner).IsValid);
    }

    [Fact]
    public void ReorderingMustBeACompletePermutationOfCurrentImages()
    {
        var context = new ImageOrderContext(1, "owner", [2, 3, 4]);
        Assert.True(validation.ValidateOrder(new(1, [4, 2, 3]), context, Owner).IsValid);
        foreach (var ids in new long[][] { [2, 3], [2, 2, 4], [2, 3, 9], [0, 3, 4] })
            Assert.False(validation.ValidateOrder(new(1, ids), context, Owner).IsValid);
        Assert.False(validation.ValidateOrder(new(1, null), context, Owner).IsValid);
    }
}
