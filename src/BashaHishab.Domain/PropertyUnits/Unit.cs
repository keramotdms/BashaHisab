namespace BashaHishab.Domain.PropertyUnits;

// Persistence data shape; no business workflow is implemented here.
public sealed class Unit
{
    public long Id { get; set; }

    public long PropertyId { get; set; }

    public string UnitLabel { get; set; } = string.Empty;

    public decimal DefaultRent { get; set; }

    public string? PropertyType { get; set; }

    public int Bedrooms { get; set; }

    public int Bathrooms { get; set; }

    public int? Size { get; set; }

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

