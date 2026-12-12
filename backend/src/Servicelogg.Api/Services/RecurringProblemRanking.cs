using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public static class RecurringProblemRanking
{
    public static IReadOnlyList<RecurringProblemDto> TopFive(IEnumerable<Problem> problems) => [];
}
