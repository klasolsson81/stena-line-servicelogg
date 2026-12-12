namespace Servicelogg.Api.Domain;

// The combination of category and place that recurring problems are grouped on. The top five list and M-2 both use it,
// so that they cannot count a place differently.
public static class ProblemCombination
{
    public static (ProblemCategory Category, string Location) Of(ProblemCategory category, string location) =>
        (category, ProblemLocation.Normalize(location));
}
