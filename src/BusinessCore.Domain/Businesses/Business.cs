using System.Text;

namespace BusinessCore.Domain.Businesses;

public sealed class Business
{
    private Business() { }

    public Business(string name, string timeZone, string currency) : this(Guid.CreateVersion7(), name, timeZone, currency) { }

    public Business(Guid id, string name, string timeZone, string currency)
    {
        if (id == Guid.Empty) throw new ArgumentException("A business ID is required.", nameof(id));
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmedName = name.Trim();
        if (trimmedName.EnumerateRunes().Count() > 160)
        {
            throw new ArgumentException("Business name must contain at most 160 characters.", nameof(name));
        }

        Id = id;
        Name = trimmedName;
        CreatedAt = DateTime.UtcNow;
        Settings = new BusinessSettings(Id, timeZone, currency);
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public DateTime? ArchivedAt { get; private set; }
    public BusinessSettings Settings { get; private set; } = null!;

    public void Archive()
    {
        ArchivedAt ??= DateTime.UtcNow;
    }
}
