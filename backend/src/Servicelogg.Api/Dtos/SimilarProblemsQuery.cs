using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The two fields of the form that decide whether a problem is similar to an open one (UC-1.A3). The unit comes from
// the token, not from the query.
public sealed record SimilarProblemsQuery
{
    public ProblemCategory? Category { get; init; }

    public string? Location { get; init; }
}
