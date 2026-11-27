using System.Text;
using System.ComponentModel.DataAnnotations;

namespace BusinessCore.Domain.Customers;

public sealed class Customer
{
    private Customer() { }

    public Customer(Guid businessId, string displayName, string? email = null, string? phone = null, Guid? userId = null)
    {
        if (businessId == Guid.Empty) throw new ArgumentException("Business ID is required.", nameof(businessId));
        if (userId == Guid.Empty) throw new ArgumentException("A linked user ID must be nonempty.", nameof(userId));
        UserId = userId;
        BusinessId = businessId;
        Id = Guid.CreateVersion7();
        Update(displayName, email, phone);
    }

    public void Update(string displayName, string? email, string? phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        displayName = displayName.Trim();
        ArgumentOutOfRangeException.ThrowIfGreaterThan(displayName.EnumerateRunes().Count(), 160, nameof(displayName));
        if (displayName.Contains('\0')) throw new ArgumentException("Invalid display name.", nameof(displayName));
        email = email?.Trim();
        phone = phone?.Trim();
        if (email is not null && (email.Contains('\0') || email.EnumerateRunes().Count() > 256 || !new EmailAddressAttribute().IsValid(email)))
        {
            throw new ArgumentException("Invalid customer email.", nameof(email));
        }
        if (phone is not null && (phone.Contains('\0') || phone.EnumerateRunes().Count() > 40 || !new PhoneAttribute().IsValid(phone)))
        {
            throw new ArgumentException("Invalid customer phone.", nameof(phone));
        }

        DisplayName = displayName;
        Email = email;
        Phone = phone;
    }

    public Guid BusinessId { get; private set; }
    public Guid Id { get; private set; }
    public string DisplayName { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public Guid? UserId { get; private set; }
    public DateTime? ArchivedAt { get; private set; }

    public void Archive(DateTimeOffset? at = null)
    {
        ArchivedAt ??= at?.UtcDateTime ?? DateTime.UtcNow;
    }
}
