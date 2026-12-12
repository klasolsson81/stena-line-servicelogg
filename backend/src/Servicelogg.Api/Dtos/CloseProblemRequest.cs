using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

public sealed record CloseProblemRequest
{
    public ProblemStatus? Status { get; init; }

    public string? ClosingNote { get; init; }
}
