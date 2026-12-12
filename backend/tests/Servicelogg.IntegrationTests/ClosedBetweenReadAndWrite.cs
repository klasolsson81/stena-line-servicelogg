using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.IntegrationTests;

// The real repository, except that someone else closes the problem in the database right after the service has read
// it to change it. That is the race between a change and a close, made certain.
public sealed class ClosedBetweenReadAndWrite(ProblemRepository inner, IServiceScopeFactory scopes) : IProblemRepository
{
    public const string ClosingNote = "Stängd av någon annan under tiden";

    public static void Use(IServiceCollection services)
    {
        services.AddScoped<ProblemRepository>();
        services.RemoveAll<IProblemRepository>();
        services.AddScoped<IProblemRepository>(provider => new ClosedBetweenReadAndWrite(
            provider.GetRequiredService<ProblemRepository>(), provider.GetRequiredService<IServiceScopeFactory>()));
    }

    public void Add(Problem problem) => inner.Add(problem);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => inner.SaveChangesAsync(cancellationToken);

    public Task<bool> SaveIfStillOpenAsync(CancellationToken cancellationToken) =>
        inner.SaveIfStillOpenAsync(cancellationToken);

    public Task<Problem?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        inner.FindAsync(id, cancellationToken);

    public Task<Problem?> FindOpenOnUnitAsync(Guid id, Unit unit, CancellationToken cancellationToken) =>
        inner.FindOpenOnUnitAsync(id, unit, cancellationToken);

    public Task<List<Problem>> ListOpenOnUnitAsync(Unit unit, CancellationToken cancellationToken) =>
        inner.ListOpenOnUnitAsync(unit, cancellationToken);

    public async Task<Problem?> FindOpenOnUnitToChangeAsync(Guid id, Unit unit, CancellationToken cancellationToken)
    {
        var problem = await inner.FindOpenOnUnitToChangeAsync(id, unit, cancellationToken);

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Problems
            .Where(p => p.Id == id)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(p => p.Status, ProblemStatus.Fixed)
                    .SetProperty(p => p.ClosingNote, ClosingNote)
                    .SetProperty(p => p.ClosedAt, DateTimeOffset.UnixEpoch),
                cancellationToken);
        return problem;
    }
}
