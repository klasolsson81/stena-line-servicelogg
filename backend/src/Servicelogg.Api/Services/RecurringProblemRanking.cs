using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

// The rule for recurring problems (docs/06, Återkommande räknas fram och lagras inte): the combinations of category
// and normalized location that occur at least twice, the most common first, and at most five of them.
public static class RecurringProblemRanking
{
    public const int MaxShown = 5;
    private const int MinOccurrences = 2;

    // The problems are the ones in the window. A closed problem counts like an open one, also one that cannot be
    // fixed on board (AK-3.1.1). Equal count and time are ordered by the combination itself, so that the order does
    // not depend on the order that the database returned the problems in.
    public static IReadOnlyList<RecurringProblemDto> TopFive(IEnumerable<ProblemOccurrence> problems) =>
        problems
            .GroupBy(problem => (problem.Category, Location: ProblemLocation.Normalize(problem.Location)))
            .Where(group => group.Count() >= MinOccurrences)
            .Select(group => (group.Key, Recurring: ToDto(group)))
            .OrderByDescending(entry => entry.Recurring.Count)
            .ThenByDescending(entry => entry.Recurring.LastReportedAt)
            .ThenBy(entry => entry.Key.Category)
            .ThenBy(entry => entry.Key.Location, StringComparer.Ordinal)
            .Select(entry => entry.Recurring)
            .Take(MaxShown)
            .ToList();

    private static RecurringProblemDto ToDto(IGrouping<(ProblemCategory Category, string Location), ProblemOccurrence> group)
    {
        var newestFirst = group.OrderByDescending(problem => problem.CreatedAt).ToList();
        var latest = newestFirst[0];
        return new RecurringProblemDto(
            group.Key.Category,
            latest.Location,
            newestFirst.Count,
            newestFirst.Count(problem => problem.Status == ProblemStatus.Open),
            latest.CreatedAt,
            newestFirst.Select(problem => problem.Id).ToList());
    }
}
