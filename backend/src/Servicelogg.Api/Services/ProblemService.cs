using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class ProblemService(
    IProblemRepository problems, IDepartureRepository departures, IUnitRepository units, TimeProvider timeProvider)
    : IProblemService
{
    // The server sets everything but the four fields from the form: the unit and the creator from the token, and the
    // time and the departure from the clock (MB-2.3).
    public async Task<ProblemDto?> CreateAsync(
        CurrentUser user, CreateProblemRequest request, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The UnitStaff policy lets only users with a unit in.");
        var now = timeProvider.GetUtcNow();

        // [ApiController] has validated the request, so all four fields are set.
        var problem = new Problem
        {
            Category = request.Category!.Value,
            Location = request.Location!,
            Severity = request.Severity!.Value,
            Description = request.Description!,
            Status = ProblemStatus.Open,
            CreatedById = user.Id,
            CreatedAt = now,
        };

        if (unit.Type == UnitType.Ship)
        {
            var departureId = await departures.FindCurrentIdAsync(unit.Id, now, cancellationToken);
            if (departureId is null)
            {
                return null;
            }

            problem.ShipId = unit.Id;
            problem.ReportedDepartureId = departureId;
        }
        else
        {
            problem.TerminalId = unit.Id;
        }

        problems.Add(problem);
        await problems.SaveChangesAsync(cancellationToken);
        return await GetAsync(user, problem.Id, cancellationToken);
    }

    public async Task<ProblemDto?> GetAsync(CurrentUser user, Guid id, CancellationToken cancellationToken)
    {
        var problem = await FindVisibleAsync(user, id, cancellationToken);
        return problem is null ? null : ProblemDto.From(problem);
    }

    // The route manager sees the whole route, also the closed problems. Staff and shift leaders see the open problems
    // on their own unit (#33). A user who is neither sees nothing.
    private Task<Problem?> FindVisibleAsync(CurrentUser user, Guid id, CancellationToken cancellationToken)
    {
        if (user.Role == Roles.RouteManager)
        {
            return problems.FindAsync(id, cancellationToken);
        }

        return user.Unit is { } unit
            ? problems.FindOpenOnUnitAsync(id, unit, cancellationToken)
            : Task.FromResult<Problem?>(null);
    }

    public async Task<UnitProblemsDto?> GetOpenAsync(
        CurrentUser user, UnitQuery query, CancellationToken cancellationToken)
    {
        var unit = user.Role == Roles.RouteManager ? query.Chosen() : user.Unit;
        if (unit is null || await units.FindNameAsync(unit, cancellationToken) is not { } name)
        {
            return null;
        }

        var currentDeparture = unit.Type == UnitType.Ship
            ? await departures.FindCurrentAsync(unit.Id, timeProvider.GetUtcNow(), cancellationToken)
            : null;
        var open = await problems.ListOpenOnUnitAsync(unit, cancellationToken);

        // Severity is stored as text, which the database would sort by the alphabet. A unit has few open problems, so
        // they are sorted here by the enum, where Low < Medium < High (AK-1.2.1).
        return new UnitProblemsDto(
            unit.Type,
            unit.Id,
            name,
            currentDeparture is null ? null : DepartureRefDto.Of(currentDeparture),
            open.OrderByDescending(p => p.Severity).ThenBy(p => p.CreatedAt).Select(ProblemDto.From).ToList());
    }
}
