namespace BashaHishab.Domain.PropertyUnits;

// Persistence data shape; no business workflow is implemented here.
public sealed class Property
{
    public long Id { get; set; }

    public string LandlordId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public string CityTown { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

