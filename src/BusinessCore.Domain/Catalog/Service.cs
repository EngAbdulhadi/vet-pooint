using System.Text;

namespace BusinessCore.Domain.Catalog;

public sealed class Service
{
    private Service() { }

    public Service(Guid businessId, string name, int durationMinutes, decimal price)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(name, durationMinutes, price);
    }

    public void Update(string name, int durationMinutes, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        name = name.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(name.EnumerateRunes().Count(), 160, nameof(name));
        if (name.Contains('\0')) throw new ArgumentException("Invalid service name.", nameof(name));

        ArgumentOutOfRangeException.ThrowIfLessThan(durationMinutes, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(durationMinutes, 1440);
        if (price < 0 || price > 999_999_999_999_999.9999m || decimal.Round(price, 4) != price)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Price must fit a nonnegative numeric(19,4).");
        }

        Name = name;
        DurationMinutes = durationMinutes;
        Price = price;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public int DurationMinutes { get; private set; }
    public decimal Price { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public void Archive(DateTimeOffset? at = null)
    {
        ArchivedAt ??= at?.UtcDateTime ?? DateTime.UtcNow;
    }
}
