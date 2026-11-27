using System.Data;
using BusinessCore.Domain.Audit;
using BusinessCore.Domain.Businesses;
using BusinessCore.Infrastructure.Identity;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace BusinessCore.Infrastructure.Provisioning;

public enum BootstrapResult
{
    Ready, Created, InvalidBusinessId, BusinessMismatch, AlreadyProvisioned, IncompleteDeployment,
    InvalidBusiness, MailboxNotVerified, EmailInUse, InvalidAccount, WeakPassword, OwnerRoleMissing
}

// Called only by the administrative CLI. Each invocation owns a fresh scope, including Identity's EF store.
public static class FirstOwnerBootstrap
{
    public static async Task<BootstrapResult> CreateAsync(IServiceProvider services, IConfiguration configuration,
        Guid expectedBusinessId, string name, string zone, string currency, OwnerMailboxChallenge mailbox, string response, string password,
        CancellationToken token = default)
    {
        if (!TryBusinessId(configuration, out var id)) return BootstrapResult.InvalidBusinessId;
        if (id != expectedBusinessId) return BootstrapResult.BusinessMismatch;
        if (mailbox == null || !mailbox.Redeem(response)) return BootstrapResult.MailboxNotVerified;
        if (string.IsNullOrEmpty(password)) return BootstrapResult.WeakPassword;
        Business business;
        try { business = new Business(id, name, zone, currency); }
        catch (ArgumentException) { return BootstrapResult.InvalidBusiness; }

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);
        // There is no business row to lock yet. Serialize even operators who supplied different IDs.
        await db.Database.ExecuteSqlRawAsync("LOCK TABLE business IN SHARE ROW EXCLUSIVE MODE", token);
        var existing = await db.Businesses.Select(b => b.Id).Take(2).ToListAsync(token);
        if (existing.Count != 0)
            return existing.Count == 1 && existing[0] == id ? BootstrapResult.AlreadyProvisioned : BootstrapResult.BusinessMismatch;
        var owner = MembershipPermissions.OwnerRoleId;
        if (!await db.Roles.AnyAsync(r => r.Id == owner && r.NormalizedName == "OWNER", token))
            return BootstrapResult.OwnerRoleMissing;
        if (await users.FindByEmailAsync(mailbox.Email) != null) return BootstrapResult.EmailInUse;

        db.Add(business);
        await db.SaveChangesAsync(token);
        var user = new ApplicationUser { UserName = mailbox.Email, Email = mailbox.Email, EmailConfirmed = true };
        IdentityResult created;
        try { created = await users.CreateAsync(user, password); }
        catch (DbUpdateException ex) when (ex.GetBaseException() is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "EmailIndex" or "UserNameIndex" })
        {
            return BootstrapResult.EmailInUse;
        }
        if (!created.Succeeded)
        {
            if (created.Errors.Any(e => e.Code is "DuplicateEmail" or "DuplicateUserName")) return BootstrapResult.EmailInUse;
            return created.Errors.Any(e => e.Code.StartsWith("Password", StringComparison.Ordinal))
                ? BootstrapResult.WeakPassword : BootstrapResult.InvalidAccount;
        }

        db.Add(new BusinessMembership(id, user.Id, owner));
        db.Add(new AuditLog(id, AuditAction.Created, nameof(BusinessMembership),
            new Dictionary<string, Guid> { ["business_id"] = id, ["user_id"] = user.Id }));
        await db.SaveChangesAsync(token);
        await tx.CommitAsync(token);
        return BootstrapResult.Created;
    }

    public static async Task<BootstrapResult> CheckAsync(IServiceProvider services, IConfiguration configuration,
        bool verifyOwner, CancellationToken token = default)
    {
        if (!TryBusinessId(configuration, out var id)) return BootstrapResult.InvalidBusinessId;
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BusinessCoreDbContext>();
        if ((await db.Database.GetPendingMigrationsAsync(token)).Any())
            return BootstrapResult.IncompleteDeployment;
        var activeMembers = AppointmentAccess.ActiveMembers(db, id, DateTimeOffset.UtcNow);
        var rows = await db.Businesses.Select(b => new
        {
            b.Id, b.ArchivedAt,
            HasSettings = db.BusinessSettings.Any(s => s.BusinessId == b.Id),
            HasOwner = !verifyOwner || activeMembers.Any(m => m.RoleId == MembershipPermissions.OwnerRoleId && m.EmailConfirmed)
        }).Take(2).ToListAsync(token);
        if (rows.Count == 0) return BootstrapResult.IncompleteDeployment;
        if (rows.Count != 1 || rows[0].Id != id) return BootstrapResult.BusinessMismatch;
        return rows[0].ArchivedAt == null && rows[0].HasSettings && rows[0].HasOwner
            ? BootstrapResult.Ready : BootstrapResult.IncompleteDeployment;
    }

    public static bool TryBusinessId(IConfiguration configuration, out Guid id) =>
        Guid.TryParse(configuration["BusinessCore:BusinessId"], out id) && id != Guid.Empty;
}
