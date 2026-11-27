using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace BusinessCore.Infrastructure.Provisioning;

// The local provisioning operator delivers this challenge to the named mailbox outside the application.
public sealed class OwnerMailboxChallenge
{
    private readonly TimeProvider clock;
    private readonly long issuedAt;
    private int used;
    public string Email { get; }
    public string Code { get; }

    private OwnerMailboxChallenge(string email, TimeProvider clock)
    {
        Email = email;
        Code = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        this.clock = clock;
        issuedAt = clock.GetTimestamp();
    }

    public static OwnerMailboxChallenge? Issue(string? email, TimeProvider clock)
    {
        email = email?.Trim();
        if (string.IsNullOrEmpty(email) || email.Length > 256 || email.Any(char.IsControl)
            || !new EmailAddressAttribute().IsValid(email)) return null;
        return new OwnerMailboxChallenge(email, clock);
    }

    internal bool Redeem(string? response) =>
        Interlocked.Exchange(ref used, 1) == 0 && clock.GetElapsedTime(issuedAt) < TimeSpan.FromMinutes(10)
        && string.Equals(response, Code, StringComparison.OrdinalIgnoreCase);
}
