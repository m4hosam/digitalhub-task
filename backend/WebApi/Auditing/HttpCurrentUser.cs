using System.Security.Claims;
using Core.Auditing;

namespace WebApi.Auditing;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string? Id
    {
        get
        {
            var identity = accessor.HttpContext?.User.Identities.FirstOrDefault(identity => identity.IsAuthenticated);
            return identity?.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? identity?.FindFirst("sub")?.Value;
        }
    }
}
