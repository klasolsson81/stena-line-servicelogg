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
        var departureId = await ShipDepartureIdAsync(problem, now, cancellationToken);
        return ProblemDto.From(
            problem, CanEdit(user, problem, departureId, now), ShiftRule.IsFlagged(problem, departureId, now));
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
        var departureId = await ShipDepartureIdAsync(problem, now, cancellationToken);
        if (!CanEdit(user, problem, departureId, now))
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
            ? ProblemResult.Done(
                ProblemDto.From(problem, canEdit: true, ShiftRule.IsFlagged(problem, departureId, now)))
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
    // for the ship's current departure once and passes it for every problem.
    private static bool CanEdit(CurrentUser user, Problem problem, int? currentDepartureId, DateTimeOffset now) =>
        problem.Status == ProblemStatus.Open
        && (user.Role == Roles.ShiftLeader
            || (user.Role == Roles.Staff
                && problem.CreatedById == user.Id
                && !ShiftRule.HasEnded(problem, currentDepartureId, now)));

    // The current departure of the problem's ship, for CanEdit and the flag. Staff only see the problems on their own
    // unit, so for them it is their own ship's current departure. A terminal has no departures.
    private async Task<int?> ShipDepartureIdAsync(
        Problem problem, DateTimeOffset now, CancellationToken cancellationToken) =>
        problem.ShipId is { } shipId ? await departures.FindCurrentIdAsync(shipId, now, cancellationToken) : null;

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
        var departureId = currentDeparture?.Id;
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
                .Select(p => ProblemDto.From(
                    p, CanEdit(user, p, departureId, now), ShiftRule.IsFlagged(p, departureId, now)))
                .ToList());
    }

    // The comparison is made here and not in the database, with the same normalization as the top five (KF-12), so that
    // the case of å, ä and ö does not depend on the database's collation. A unit has few open problems, as in
    // GetOpenAsync. [ApiController] has validated the query, so both fields are set.
    public async Task<List<ProblemDto>> GetSimilarAsync(
        CurrentUser user, SimilarProblemsQuery query, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The UnitStaff policy lets only users with a unit in.");
        var now = timeProvider.GetUtcNow();
        var departureId = unit.Type == UnitType.Ship
            ? await departures.FindCurrentIdAsync(unit.Id, now, cancellationToken)
            : null;
        var location = ProblemLocation.Normalize(query.Location!);
        var open = await problems.ListOpenOnUnitAsync(unit, cancellationToken);

        return open
            .Where(p => p.Category == query.Category && ProblemLocation.Normalize(p.Location) == location)
            .OrderBy(p => p.CreatedAt)
            .Select(p => ProblemDto.From(
                p, CanEdit(user, p, departureId, now), ShiftRule.IsFlagged(p, departureId, now)))
            .ToList();
    }

    // The ShiftLeader policy has let only shift leaders in. The problem is looked up on the user's unit and among the
    // open ones, so another unit's problem and a closed one give the same not found as one that does not exist.
    public async Task<ProblemResult> AssignAsync(
        CurrentUser user, Guid id, AssignProblemRequest request, CancellationToken cancellationToken)
    {
        var unit = user.Unit
            ?? throw new InvalidOperationException("The ShiftLeader policy lets only users with a unit in.");
        var problem = await problems.FindOpenOnUnitToChangeAsync(id, unit, cancellationToken);
        if (problem is null)
        {
            return ProblemResult.NotFound;
        }

        // [ApiController] has validated the request, so the name is set.
        problem.Assign(request.AssigneeName!);

        // Another shift leader may have closed the problem since it was read. It is then not assigned.
        if (!await problems.SaveIfStillOpenAsync(cancellationToken))
        {
            return ProblemResult.NotFound;
        }

        var now = timeProvider.GetUtcNow();
        var departureId = await ShipDepartureIdAsync(problem, now, cancellationToken);
        return ProblemResult.Done(
            ProblemDto.From(problem, canEdit: true, ShiftRule.IsFlagged(problem, departureId, now)));
    }
}
