using System.Security.Claims;
using BusinessCore.Application.Identity;
using Microsoft.AspNetCore.Identity;

namespace VetPooint.Web.Infrastructure;

internal sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId => accessor.HttpContext?.User.Identity is ClaimsIdentity { IsAuthenticated: true } identity
        && identity.AuthenticationType == IdentityConstants.ApplicationScheme
        && Guid.TryParse(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;
}
