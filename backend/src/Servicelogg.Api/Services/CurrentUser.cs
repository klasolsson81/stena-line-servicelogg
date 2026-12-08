using System.Security.Claims;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

public sealed record CurrentUser(string Id, string Role, Unit? Unit)
{
    public static CurrentUser From(ClaimsPrincipal principal) => throw new NotImplementedException();
}
