using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public static class ProblemQueries
{
    // What ProblemDto shows: the unit's name, the departures' codes and terminals, and the people's names.
    public static IQueryable<Problem> IncludeDetails(this IQueryable<Problem> problems) => problems
        .Include(p => p.Ship)
        .Include(p => p.Terminal)
        .Include(p => p.ReportedDeparture!.FromTerminal)
        .Include(p => p.ReportedDeparture!.ToTerminal)
        .Include(p => p.ResolvedDeparture!.FromTerminal)
        .Include(p => p.ResolvedDeparture!.ToTerminal)
        .Include(p => p.CreatedBy)
        .Include(p => p.ClosedBy);
}
