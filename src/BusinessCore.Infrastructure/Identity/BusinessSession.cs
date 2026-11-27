using System.Security.Claims;
using BusinessCore.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BusinessCore.Infrastructure.Identity;

public sealed class BusinessSession(BusinessCoreDbContext db, Guid businessId, TimeProvider clock)
{
    internal const string BusinessClaim = "business_id";
    internal Guid BusinessId => businessId;

    public Task<bool> IsEligibleAsync(Guid userId, CancellationToken token) =>
        businessId == Guid.Empty ? Task.FromResult(false) :
        AppointmentAccess.ActiveMembers(db, businessId, clock.GetUtcNow()).AnyAsync(m =>
            m.UserId == userId && m.EmailConfirmed && db.Businesses.Any(b => b.Id == businessId && b.ArchivedAt == null), token);

    internal static async Task ValidateCookieAsync(CookieValidatePrincipalContext context)
    {
        var services = context.HttpContext.RequestServices;
        var session = services.GetRequiredService<BusinessSession>();
        var signIn = services.GetRequiredService<SignInManager<ApplicationUser>>();
        if (Guid.TryParse(context.Principal?.FindFirstValue(BusinessClaim), out var issuedFor) && issuedFor == session.BusinessId
            && context.Principal != null && await signIn.ValidateSecurityStampAsync(context.Principal) is { } user
            && !user.TwoFactorEnabled && await session.IsEligibleAsync(user.Id, context.HttpContext.RequestAborted)) return;
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }
}

// Only server-derived account identifiers enter the ticket. Business permissions are read at operation time.
internal sealed class SessionPrincipalFactory(IOptions<IdentityOptions> options, BusinessSession session) : IUserClaimsPrincipalFactory<ApplicationUser>
{
    public Task<ClaimsPrincipal> CreateAsync(ApplicationUser user)
    {
        var types = options.Value.ClaimsIdentity;
        var identity = new ClaimsIdentity(IdentityConstants.ApplicationScheme, types.UserNameClaimType, types.RoleClaimType);
        identity.AddClaim(new(types.UserIdClaimType, user.Id.ToString()));
        identity.AddClaim(new(types.UserNameClaimType, user.UserName!));
        identity.AddClaim(new(types.SecurityStampClaimType, user.SecurityStamp!));
        identity.AddClaim(new(BusinessSession.BusinessClaim, session.BusinessId.ToString()));
        return Task.FromResult(new ClaimsPrincipal(identity));
    }
}
