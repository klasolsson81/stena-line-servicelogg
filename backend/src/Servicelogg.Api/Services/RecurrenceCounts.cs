using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

// M-2 for one ship. The combinations of category and normalized place that were reported at least twice in the earlier
// period, the reports of them in that period (Before) and the reports of the same combinations in the later one (Now).
// And of the later period, the combinations reported at least twice and the reports in the top five list, which is the
// ranking that V-7 shows. The rule for a recurring combination and the grouping are those of the top five list.
public readonly record struct RecurrenceCounts(
    int Combinations, int Before, int Now, int CombinationsNow, int TopFiveReports)
{
    public static RecurrenceCounts Of(IReadOnlyCollection<Problem> earlier, IReadOnlyCollection<Problem> later)
    {
        var recurring = earlier
            .GroupBy(Combination)
            .Where(group => group.Count() >= RecurringProblemRanking.MinOccurrences)
            .ToDictionary(group => group.Key, group => group.Count());

        return new RecurrenceCounts(
            recurring.Count,
            recurring.Values.Sum(),
            later.Count(problem => recurring.ContainsKey(Combination(problem))),
            later.GroupBy(Combination).Count(group => group.Count() >= RecurringProblemRanking.MinOccurrences),
            RecurringProblemRanking.TopFive(later.Select(ToOccurrence)).Sum(recurring => recurring.Count));
    }

    private static (ProblemCategory Category, string Location) Combination(Problem problem) =>
        ProblemCombination.Of(problem.Category, problem.Location);

    private static ProblemOccurrence ToOccurrence(Problem problem) =>
        new(problem.Id, problem.Category, problem.Location, problem.Status, problem.CreatedAt);
}
