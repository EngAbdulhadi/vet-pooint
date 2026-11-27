using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BusinessCore.Infrastructure.Identity;

internal static class IdentityModelConfiguration
{
    public static void Configure(ModelBuilder model)
    {
        var user = model.Entity<ApplicationUser>();
        user.Property(u => u.UserName).IsRequired();
        user.Property(u => u.NormalizedUserName).IsRequired();
        user.Property(u => u.Email).IsRequired();
        user.Property(u => u.NormalizedEmail).IsRequired();
        user.Property(u => u.SecurityStamp).IsRequired();
        user.Property(u => u.ConcurrencyStamp).IsRequired();
        user.Property(u => u.PhoneNumber).HasMaxLength(256);
        user.HasIndex(u => u.NormalizedEmail).IsUnique();
        user.ToTable("AspNetUsers", table =>
        {
            table.HasCheckConstraint("ck_user_identifiers_nonblank", """
                "UserName" ~ '[^[:space:]]' AND "NormalizedUserName" ~ '[^[:space:]]'
                AND "Email" ~ '[^[:space:]]' AND "NormalizedEmail" ~ '[^[:space:]]'
                """);
            table.HasCheckConstraint("ck_user_access_failed_count", """ "AccessFailedCount" >= 0 """);
            table.HasCheckConstraint("ck_user_lockout_end_finite", """isfinite("LockoutEnd")""");
        });

        var role = model.Entity<ApplicationRole>();
        role.Property(r => r.Name).IsRequired();
        role.Property(r => r.NormalizedName).IsRequired();
        role.Property(r => r.ConcurrencyStamp).IsRequired();
        role.ToTable("AspNetRoles", table => table.HasCheckConstraint("ck_role_names_nonblank",
            """ "Name" ~ '[^[:space:]]' AND "NormalizedName" ~ '[^[:space:]]' """));

        var roleClaim = model.Entity<IdentityRoleClaim<Guid>>();
        roleClaim.Property(c => c.ClaimType).IsRequired();
        roleClaim.Property(c => c.ClaimValue).IsRequired();
        roleClaim.HasIndex(c => new { c.RoleId, c.ClaimType, c.ClaimValue }).IsUnique();
        roleClaim.ToTable("AspNetRoleClaims", table => table.HasCheckConstraint("ck_role_claim_permission", $"""
            "ClaimType" = 'permission' AND "ClaimValue" IN ('business.settings.read', 'business.settings.manage', 'business.memberships.manage', '{BookingPermissions.Schedule}', '{BookingPermissions.Self}', '{BookingPermissions.Manage}', '{BookingPermissions.ManageAssigned}', '{BookingPermissions.CancelSelf}', '{BookingPermissions.ManageCalendar}', '{CatalogPermissions.Customers}', '{CatalogPermissions.Staff}', '{CatalogPermissions.Services}')
            """));

        // Keep the v2 key lengths for contexts constructed without the Identity service provider.
        var login = model.Entity<IdentityUserLogin<Guid>>();
        login.Property(l => l.LoginProvider).HasMaxLength(128);
        login.Property(l => l.ProviderKey).HasMaxLength(128);
        login.ToTable("AspNetUserLogins", table => table.HasCheckConstraint("ck_login_identifiers_nonblank",
            """ "LoginProvider" ~ '[^[:space:]]' AND "ProviderKey" ~ '[^[:space:]]' """));
        var token = model.Entity<IdentityUserToken<Guid>>();
        token.Property(t => t.LoginProvider).HasMaxLength(128);
        token.Property(t => t.Name).HasMaxLength(128);
        token.ToTable("AspNetUserTokens", table => table.HasCheckConstraint("ck_token_identifiers_nonblank",
            """ "LoginProvider" ~ '[^[:space:]]' AND "Name" ~ '[^[:space:]]' """));

        var owner = MembershipPermissions.OwnerRoleId;
        var manager = Guid.Parse("51495660-07bc-475d-91eb-e96370d4b50c");
        var customer = BookingPermissions.CustomerRoleId;
        var staff = Guid.Parse("2c5d8309-ff12-4bce-a321-7fb7796c9727");
        role.HasData(Role(owner, "Owner"), Role(manager, "Manager"),
            Role(staff, "Staff"),
            Role(customer, "Customer"));
        roleClaim.HasData(
            Permission(-1, owner, "business.settings.read"),
            Permission(-2, owner, "business.settings.manage"),
            Permission(-3, owner, MembershipPermissions.Manage),
            Permission(-4, manager, "business.settings.read"),
            Permission(-5, owner, BookingPermissions.Schedule),
            Permission(-6, manager, BookingPermissions.Schedule),
            Permission(-7, customer, BookingPermissions.Self),
            Permission(-8, owner, BookingPermissions.Manage),
            Permission(-9, manager, BookingPermissions.Manage),
            Permission(-10, staff, BookingPermissions.ManageAssigned),
            Permission(-11, customer, BookingPermissions.CancelSelf),
            Permission(-12, owner, BookingPermissions.ManageCalendar),
            Permission(-13, manager, BookingPermissions.ManageCalendar),
            Permission(-14, owner, CatalogPermissions.Customers),
            Permission(-15, manager, CatalogPermissions.Customers),
            Permission(-16, owner, CatalogPermissions.Staff),
            Permission(-17, manager, CatalogPermissions.Staff),
            Permission(-18, owner, CatalogPermissions.Services),
            Permission(-19, manager, CatalogPermissions.Services));
    }

    private static object Role(Guid id, string name) =>
        new { Id = id, Name = name, NormalizedName = name.ToUpperInvariant(), ConcurrencyStamp = id.ToString() };

    private static IdentityRoleClaim<Guid> Permission(int id, Guid roleId, string value) =>
        new() { Id = id, RoleId = roleId, ClaimType = "permission", ClaimValue = value };
}
