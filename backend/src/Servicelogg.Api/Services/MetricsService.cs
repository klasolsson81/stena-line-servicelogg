using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

// The measures in docs/06 (Mätvärden), counted from the problems the app already keeps. What counts as a shift is
// ShiftRule's: it is asked at the time the problem was closed, or now while the problem is open.
public class MetricsService(
    IMetricsRepository metrics, IDepartureRepository departures, IUnitRepository units, TimeProvider timeProvider)
    : IMetricsService
{
    public static readonly TimeSpan Period = TimeSpan.FromDays(30);

    public async Task<MetricsDto> GetAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var from = now - Period;
        var logged = await metrics.ListProblemsCreatedSinceAsync(from, cancellationToken);
        var high = logged.Where(p => p.Severity == ProblemSeverity.High).ToList();
        var currentDepartures = await CurrentDeparturesAsync(high, now, cancellationToken);

        return new MetricsDto(
            from,
            now,
            new RatioDto(logged.Count(WasFixedWithinShift), logged.Count),
            new RatioDto(high.Count(p => WasOpenOverShift(p, currentDepartures, now)), high.Count),
            await RecurrenceAsync(logged, from, cancellationToken));
    }

    // M-2: the ships' problems of the period against those of the 30 days before it, which end where the period starts.
    private async Task<RecurrenceDto> RecurrenceAsync(
        List<Problem> logged, DateTimeOffset from, CancellationToken cancellationToken)
    {
        var previousFrom = from - Period;
        var previous = await metrics.ListShipProblemsCreatedBetweenAsync(previousFrom, from, cancellationToken);
        var ships = await units.ListShipsAsync(cancellationToken);

        var perShip = ships
            .Select(ship => (Ship: ship, Counts: RecurrenceCounts.Of(
                previous.Where(p => p.ShipId == ship.Id).ToList(), logged.Where(p => p.ShipId == ship.Id).ToList())))
            .ToList();

        return new RecurrenceDto(
            previousFrom,
            new ReductionDto(perShip.Sum(s => s.Counts.Before), perShip.Sum(s => s.Counts.Now)),
            perShip
                .Select(s => new ShipRecurrenceDto(
                    s.Ship.Id,
                    s.Ship.Name,
                    s.Counts.Combinations,
                    new ReductionDto(s.Counts.Before, s.Counts.Now),
                    s.Counts.CombinationsNow,
                    s.Counts.TopFiveReports))
                .ToList());
    }

    // Closed as fixed while the shift of the problem was still running when it was closed.
    private static bool WasFixedWithinShift(Problem problem) =>
        problem is { Status: ProblemStatus.Fixed, ClosedAt: { } closedAt }
        && !ShiftRule.HasEnded(problem, problem.ResolvedDepartureId, closedAt);

    // The shift had ended when the problem was closed, or has ended now when it is still open.
    private static bool WasOpenOverShift(
        Problem problem, Dictionary<int, int?> currentDepartures, DateTimeOffset now) =>
        problem.ClosedAt is { } closedAt
            ? ShiftRule.HasEnded(problem, problem.ResolvedDepartureId, closedAt)
            : ShiftRule.HasEnded(problem, CurrentDepartureOf(problem, currentDepartures), now);

    private static int? CurrentDepartureOf(Problem problem, Dictionary<int, int?> currentDepartures) =>
        problem.ShipId is { } shipId ? currentDepartures[shipId] : null;

    // Only an open problem on a ship is measured against the current departure, asked once for each ship.
    private async Task<Dictionary<int, int?>> CurrentDeparturesAsync(
        List<Problem> problems, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var current = new Dictionary<int, int?>();
        foreach (var shipId in problems.Where(p => p.ClosedAt is null).Select(p => p.ShipId).OfType<int>().Distinct())
        {
            current[shipId] = await departures.FindCurrentIdAsync(shipId, now, cancellationToken);
        }

        return current;
    }
}
