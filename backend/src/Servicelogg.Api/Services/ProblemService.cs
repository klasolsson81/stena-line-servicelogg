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
        if (problem is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var currentDepartureId = await CurrentDepartureIdAsync(user, now, cancellationToken);
        return ProblemDto.From(problem, CanEdit(user, problem, currentDepartureId, now), isFlagged: false);
    }

    // Only the four fields of the form change. The unit, the departure, the creator, the time and the status stay
    // (MB-2.3).
    public async Task<ProblemResult> UpdateAsync(
        CurrentUser user, Guid id, UpdateProblemRequest request, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The UnitStaff policy lets only users with a unit in.");
        var problem = await problems.FindOpenOnUnitToChangeAsync(id, unit, cancellationToken);
        if (problem is null)
        {
            return ProblemResult.NotFound;
        }

        var now = timeProvider.GetUtcNow();
        if (!CanEdit(user, problem, await CurrentDepartureIdAsync(user, now, cancellationToken), now))
        {
            return ProblemResult.Forbidden;
        }

        // [ApiController] has validated the request, so all four fields are set.
        problem.Category = request.Category!.Value;
        problem.Location = request.Location!;
        problem.Severity = request.Severity!.Value;
        problem.Description = request.Description!;

        // A shift leader may have closed the problem since it was read. It is then not changed, and the answer is the
        // 404 that a change sent after the close gets.
        return await problems.SaveIfStillOpenAsync(cancellationToken)
            ? ProblemResult.Done(ProblemDto.From(problem, canEdit: true, isFlagged: false))
            : ProblemResult.NotFound;
    }

    // The ShiftLeader policy has let only shift leaders in (AK-2.1.4). The closer and the time come from the token and
    // the clock, and on a ship the departure that is current now (MB-2.3).
    public async Task<ProblemResult> CloseAsync(
        CurrentUser user, Guid id, CloseProblemRequest request, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The ShiftLeader policy lets only users with a unit in.");
        var problem = await problems.FindOpenOnUnitToChangeAsync(id, unit, cancellationToken);
        if (problem is null)
        {
            return ProblemResult.NotFound;
        }

        var now = timeProvider.GetUtcNow();
        int? resolvedDepartureId = null;
        if (problem.ShipId is { } shipId)
        {
            resolvedDepartureId = await departures.FindCurrentIdAsync(shipId, now, cancellationToken);
            if (resolvedDepartureId is null)
            {
                return ProblemResult.Conflict;
            }
        }

        // [ApiController] has validated the request, so the status is a closed one and the note is not empty.
        problem.Close(request.Status!.Value, request.ClosingNote!, user.Id, now, resolvedDepartureId);

        // Another shift leader may have closed the problem since it was read. The first close then stays.
        if (!await problems.SaveIfStillOpenAsync(cancellationToken))
        {
            return ProblemResult.NotFound;
        }

        // The closed problem is read again with the departure it was resolved on and the closer's name.
        var closed = await problems.FindAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("A problem is never deleted.");
        return ProblemResult.Done(ProblemDto.From(closed, canEdit: false, isFlagged: false));
    }

    // An open problem may be changed by a shift leader, and by the staff member who created it until the shift has
    // ended (US-1.3, KF-6, KF-11). Staff and shift leaders only ever get the open problems on their own unit, and the
    // route manager changes nothing. It asks nothing, so a list of problems needs no query per problem: the list asks
    // for the current departure once with CurrentDepartureIdAsync and passes it for every problem.
    private static bool CanEdit(CurrentUser user, Problem problem, int? currentDepartureId, DateTimeOffset now) =>
        problem.Status == ProblemStatus.Open
        && (user.Role == Roles.ShiftLeader
            || (user.Role == Roles.Staff
                && problem.CreatedById == user.Id
                && !ShiftRule.HasEnded(problem, currentDepartureId, now)));

    // The current departure of the user's ship. Only staff on a ship need it for CanEdit, since a shift leader's right
    // does not end with the shift and a terminal's shift is counted in hours.
    private async Task<int?> CurrentDepartureIdAsync(
        CurrentUser user, DateTimeOffset now, CancellationToken cancellationToken) =>
        user is { Role: Roles.Staff, Unit: { Type: UnitType.Ship } ship }
            ? await departures.FindCurrentIdAsync(ship.Id, now, cancellationToken)
            : null;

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
        CurrentUser user, Unit unit, CancellationToken cancellationToken)
    {
        if (await units.FindNameAsync(unit, cancellationToken) is not { } name)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        var currentDeparture = unit.Type == UnitType.Ship
            ? await departures.FindCurrentAsync(unit.Id, now, cancellationToken)
            : null;
        var departureId = await CurrentDepartureIdAsync(user, now, cancellationToken);
        var open = await problems.ListOpenOnUnitAsync(unit, cancellationToken);

        // Severity is stored as text, which the database would sort by the alphabet. A unit has few open problems, so
        // they are sorted here by the enum, where Low < Medium < High (AK-1.2.1).
        return new UnitProblemsDto(
            unit.Type,
            unit.Id,
            name,
            currentDeparture is null ? null : DepartureRefDto.Of(currentDeparture),
            open.OrderByDescending(p => p.Severity)
                .ThenBy(p => p.CreatedAt)
                .Select(p => ProblemDto.From(p, CanEdit(user, p, departureId, now), isFlagged: false))
                .ToList());
    }
}
