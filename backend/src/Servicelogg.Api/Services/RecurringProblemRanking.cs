using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

// The rule for recurring problems (docs/06, Återkommande räknas fram och lagras inte): the combinations of category
// and normalized location that occur at least twice, the most common first, and at most five of them.
public static class RecurringProblemRanking
{
    public const int MaxShown = 5;
    private const int MinOccurrences = 2;

    // The problems are the ones in the window. A closed problem counts like an open one, also one that cannot be
    // fixed on board (AK-3.1.1).
    public static IReadOnlyList<RecurringProblemDto> TopFive(IEnumerable<Problem> problems) =>
        problems
            .GroupBy(problem => (problem.Category, Location: ProblemLocation.Normalize(problem.Location)))
            .Where(group => group.Count() >= MinOccurrences)
            .Select(ToDto)
            .OrderByDescending(recurring => recurring.Count)
            .ThenByDescending(recurring => recurring.LastReportedAt)
            .Take(MaxShown)
            .ToList();

    private static RecurringProblemDto ToDto(IGrouping<(ProblemCategory Category, string Location), Problem> group)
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
