using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests;

// Looks up the seed's problems and units by name, so that the tests do not depend on the ids the database gave them.
public static class SeededProblems
{
    public static Task<Guid> ProblemIdAsync(this ApiFactory api, string unitName, ProblemStatus status) =>
        api.QueryDatabaseAsync(db => db.Problems
            .Where(p => (p.Ship!.Name == unitName || p.Terminal!.Name == unitName) && p.Status == status)
            .Select(p => p.Id)
            .FirstAsync(TestContext.Current.CancellationToken));

    public static Task<int> CountProblemsAsync(this ApiFactory api) =>
        api.QueryDatabaseAsync(db => db.Problems.CountAsync(TestContext.Current.CancellationToken));

    public static Task<int> ShipIdAsync(this ApiFactory api, string name) =>
        api.QueryDatabaseAsync(db => db.Ships
            .Where(s => s.Name == name)
            .Select(s => s.Id)
            .SingleAsync(TestContext.Current.CancellationToken));

    public static Task<int> TerminalIdAsync(this ApiFactory api, string name) =>
        api.QueryDatabaseAsync(db => db.Terminals
            .Where(t => t.Name == name)
            .Select(t => t.Id)
            .SingleAsync(TestContext.Current.CancellationToken));
}
