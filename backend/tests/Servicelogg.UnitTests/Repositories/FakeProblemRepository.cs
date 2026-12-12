using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// The problems in a list. A problem that is added gets an id when it is saved, and a problem that is found comes with
// made-up names for its unit, departures and people, as the repository loads them from the database.
public class FakeProblemRepository : IProblemRepository
{
    private readonly List<Problem> added = [];

    public List<Problem> Saved { get; } = [];

    public void Add(Problem problem) => added.Add(problem);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var problem in added)
        {
            problem.Id = Guid.NewGuid();
            Saved.Add(problem);
        }

        added.Clear();
        return Task.CompletedTask;
    }

    // Set it to act as if someone else closed the problem after the service had read it.
    public bool ClosedBeforeSave { get; set; }

    public Task<bool> SaveIfStillOpenAsync(CancellationToken cancellationToken) =>
        Task.FromResult(!ClosedBeforeSave);

    public Task<Problem?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(WithDetails(Saved.SingleOrDefault(p => p.Id == id)));

    public Task<Problem?> FindOpenOnUnitAsync(Guid id, Unit unit, CancellationToken cancellationToken) =>
        Task.FromResult(WithDetails(Saved.SingleOrDefault(p =>
            p.Id == id
            && p.Status == ProblemStatus.Open
            && (unit.Type == UnitType.Ship ? p.ShipId : p.TerminalId) == unit.Id)));

    public Task<List<Problem>> ListOpenOnUnitAsync(Unit unit, CancellationToken cancellationToken) =>
        Task.FromResult(Saved
            .Where(p => p.Status == ProblemStatus.Open)
            .Where(p => (unit.Type == UnitType.Ship ? p.ShipId : p.TerminalId) == unit.Id)
            .Select(p => WithDetails(p)!)
            .ToList());

    // The list holds the problems themselves, so a change to the problem that is found is saved at once.
    public Task<Problem?> FindOpenOnUnitToChangeAsync(Guid id, Unit unit, CancellationToken cancellationToken) =>
        FindOpenOnUnitAsync(id, unit, cancellationToken);

    private static Problem? WithDetails(Problem? problem)
    {
        if (problem is null)
        {
            return null;
        }

        problem.Ship = problem.ShipId is { } shipId ? new Ship { Id = shipId, Name = $"Fartyg {shipId}" } : null;
        problem.Terminal = problem.TerminalId is { } terminalId
            ? new Terminal { Id = terminalId, Name = $"Terminal {terminalId}" }
            : null;
        problem.ReportedDeparture = DepartureOf(problem.ReportedDepartureId);
        problem.ResolvedDeparture = DepartureOf(problem.ResolvedDepartureId);
        problem.CreatedBy = new AppUser { Id = problem.CreatedById, DisplayName = $"Namn på {problem.CreatedById}" };
        problem.ClosedBy = problem.ClosedById is { } closedById
            ? new AppUser { Id = closedById, DisplayName = $"Namn på {closedById}" }
            : null;
        return problem;
    }

    private static Departure? DepartureOf(int? id) => id is { } departureId
        ? new Departure
        {
            Id = departureId,
            Code = $"AVG-{departureId}",
            FromTerminal = new Terminal { Name = "Terminal Göteborg" },
            ToTerminal = new Terminal { Name = "Terminal Frederikshavn" },
        }
        : null;
}
