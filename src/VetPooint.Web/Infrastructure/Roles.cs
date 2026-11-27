using System.Security.Claims;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

namespace VetPooint.Web.Infrastructure;

// Course roles are mapped onto BusinessCore roles: Owner = Admin, Staff = Veteriner, Customer = Üye.
public static class Roles
{
    public const string Admin = "Admin";
    public const string Vet = "Veteriner";
    public const string Member = "Uye";
    public const string AdminOrVet = "Admin,Veteriner";

    public static readonly Guid OwnerRoleId = Guid.Parse("d9130ad6-3483-4a5c-a0a1-07ec20c73bf1");
    public static readonly Guid StaffRoleId = Guid.Parse("2c5d8309-ff12-4bce-a321-7fb7796c9727");
    public static readonly Guid CustomerRoleId = Guid.Parse("8cdb65e3-19f2-436b-ab51-f1c9bd928c9a");

    public static string? FromRoleId(Guid roleId) =>
        roleId == OwnerRoleId ? Admin : roleId == StaffRoleId ? Vet : roleId == CustomerRoleId ? Member : null;

    public static string Label(string? role) => role switch
    {
        Admin => "Admin",
        Vet => "Veteriner",
        Member => "Üye",
        _ => "Misafir"
    };
}

public static class PrincipalExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string DisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue("vp_name") ?? user.Identity?.Name ?? "";

    public static string? GetRole(this ClaimsPrincipal user)
    {
        var role = user.FindFirstValue("vp_role");
        return role is null or "none" ? null : role;
    }
}

// Adds the product role (read from the active business membership) to every authenticated principal.
public sealed class RoleClaimsTransformation(BusinessCoreDbContext db, IConfiguration configuration) : IClaimsTransformation
{
    public async Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true || principal.HasClaim(c => c.Type == "vp_role")) return principal;
        var userId = principal.GetUserId();
        var identity = new ClaimsIdentity();
        string? role = null;
        string? name = null;
        if (userId is { } uid && Guid.TryParse(configuration["BusinessCore:BusinessId"], out var businessId))
        {
            var roleId = await db.BusinessMemberships
                .Where(m => m.BusinessId == businessId && m.UserId == uid && m.RevokedAt == null)
                .Select(m => (Guid?)m.RoleId).FirstOrDefaultAsync();
            if (roleId is { } rid) role = FromRole(rid);
            if (role == Roles.Member)
                name = await db.Customers.Where(c => c.BusinessId == businessId && c.UserId == uid).Select(c => c.DisplayName).FirstOrDefaultAsync();
            else if (role == Roles.Vet)
                name = await db.StaffMembers.Where(s => s.BusinessId == businessId && s.UserId == uid).Select(s => s.DisplayName).FirstOrDefaultAsync();
            else if (role == Roles.Admin) name = "Yönetici";
        }
        if (name != null) identity.AddClaim(new Claim("vp_name", name));
        if (role != null) identity.AddClaim(new Claim(ClaimTypes.Role, role));
        identity.AddClaim(new Claim("vp_role", role ?? "none"));
        principal.AddIdentity(identity);
        return principal;
    }

    private static string? FromRole(Guid roleId) => Roles.FromRoleId(roleId);
}
