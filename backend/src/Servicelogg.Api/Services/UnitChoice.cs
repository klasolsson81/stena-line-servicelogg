using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

// The unit whose data an overview shows: V-2, and the latest handover note (#79). Staff and shift leaders always see
// the unit in their token, and their query is never read (MB-1.3). The route manager has no unit and must choose
// exactly one ship or terminal, otherwise the query is invalid. Unit is null when a valid choice gives no unit.
public sealed record UnitChoice(Unit? Unit, bool IsValid)
{
    public const string Error = "Ange precis ett av shipId och terminalId.";

    public static UnitChoice For(CurrentUser user, UnitQuery query)
    {
        if (user.Role != Roles.RouteManager)
        {
            return new UnitChoice(user.Unit, IsValid: true);
        }

        var chosen = query.Chosen();
        return new UnitChoice(chosen, IsValid: chosen is not null);
    }
}
