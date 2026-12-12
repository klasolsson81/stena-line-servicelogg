using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public class ArchiveRepository(AppDbContext db) : IArchiveRepository
{
    private const string LikeEscape = "\\";

    public async Task<ArchivePage> SearchAsync(
        ArchiveFilter filter, int skip, int take, CancellationToken cancellationToken)
    {
        var matching = Matching(filter);
        var totalCount = await matching.CountAsync(cancellationToken);

        // The id breaks a tie, so that two problems closed in the same instant keep their place between pages.
        var problems = await matching
            .OrderByDescending(p => p.ClosedAt)
            .ThenBy(p => p.Id)
            .Skip(skip)
            .Take(take)
            .IncludeDetails()
            .ToListAsync(cancellationToken);
        return new ArchivePage(problems, totalCount);
    }

    // The archive is the closed problems. Every filter is part of the query, so nothing outside it is read.
    private IQueryable<Problem> Matching(ArchiveFilter filter)
    {
        var problems = db.Problems.AsNoTracking()
            .Where(p => filter.Status == null ? p.Status != ProblemStatus.Open : p.Status == filter.Status);

        if (filter.Text is not null)
        {
            var pattern = $"%{EscapeLike(filter.Text)}%";
            problems = problems.Where(p =>
                EF.Functions.ILike(p.Location, pattern, LikeEscape)
                || EF.Functions.ILike(p.Description, pattern, LikeEscape)
                || (p.ClosingNote != null && EF.Functions.ILike(p.ClosingNote, pattern, LikeEscape)));
        }

        if (filter.Category is { } category)
        {
            problems = problems.Where(p => p.Category == category);
        }

        // Ships and terminals have ids of their own, so each id is compared with its own column.
        if (filter.ShipId is { } shipId)
        {
            problems = problems.Where(p => p.ShipId == shipId);
        }

        if (filter.TerminalId is { } terminalId)
        {
            problems = problems.Where(p => p.TerminalId == terminalId);
        }

        if (filter.ClosedFrom is { } closedFrom)
        {
            problems = problems.Where(p => p.ClosedAt >= closedFrom);
        }

        if (filter.ClosedBefore is { } closedBefore)
        {
            problems = problems.Where(p => p.ClosedAt < closedBefore);
        }

        return problems;
    }

    // % and _ are wildcards in LIKE, and in what the user typed they are only characters.
    private static string EscapeLike(string text) => text
        .Replace(LikeEscape, LikeEscape + LikeEscape)
        .Replace("%", LikeEscape + "%")
        .Replace("_", LikeEscape + "_");
}
