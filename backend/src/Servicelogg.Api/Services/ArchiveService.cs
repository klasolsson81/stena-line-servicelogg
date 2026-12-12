using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class ArchiveService(IArchiveRepository archive) : IArchiveService
{
    // The archive is only for the route manager, who never edits, so no problem in it can be edited (AK-3.2.2).
    // A closed problem is never flagged either, as in the answer to the closing.
    public async Task<PagedResult<ProblemDto>> SearchAsync(ArchiveQuery query, CancellationToken cancellationToken)
    {
        var page = await archive.SearchAsync(
            ToFilter(query), (query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);
        return new PagedResult<ProblemDto>(
            [.. page.Problems.Select(problem => ProblemDto.From(problem, canEdit: false, isFlagged: false))],
            query.Page,
            query.PageSize,
            page.TotalCount);
    }

    private static ArchiveFilter ToFilter(ArchiveQuery query)
    {
        var text = query.Q?.Trim();
        return new ArchiveFilter(
            string.IsNullOrEmpty(text) ? null : text,
            query.Category,
            query.Status,
            query.ShipId,
            query.TerminalId,
            query.From is { } from ? StartOfDay(from) : null,
            EndOfPeriod(query.To));
    }

    // To is a whole day, so the period ends where the next day starts. The last day that a date can be has no next
    // day, and the period then has no end.
    private static DateTimeOffset? EndOfPeriod(DateOnly? to) =>
        to is { } day && day != DateOnly.MaxValue ? StartOfDay(day.AddDays(1)) : null;

    private static DateTimeOffset StartOfDay(DateOnly day) =>
        new(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
