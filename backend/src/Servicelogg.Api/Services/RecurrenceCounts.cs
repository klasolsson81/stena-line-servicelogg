using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Services;

// M-2 for one ship: the combinations of category and normalized place that were reported at least twice in the earlier
// period, the reports of them in that period, and the reports of the same combinations in the later one. The rule for
// a recurring combination and the normalization are those of the top five list.
public readonly record struct RecurrenceCounts(int Combinations, int Before, int Now)
{
    public static RecurrenceCounts Of(IEnumerable<Problem> earlier, IEnumerable<Problem> later)
    {
        var recurring = earlier
            .GroupBy(Combination)
            .Where(group => group.Count() >= RecurringProblemRanking.MinOccurrences)
            .ToDictionary(group => group.Key, group => group.Count());

        return new RecurrenceCounts(
            recurring.Count, recurring.Values.Sum(), later.Count(problem => recurring.ContainsKey(Combination(problem))));
    }

    private static (ProblemCategory Category, string Location) Combination(Problem problem) =>
        (problem.Category, ProblemLocation.Normalize(problem.Location));
}
