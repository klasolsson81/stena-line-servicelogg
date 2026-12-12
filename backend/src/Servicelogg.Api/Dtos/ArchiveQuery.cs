using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

public sealed record ArchiveQuery
{
    public string? Q { get; init; }
    public ProblemCategory? Category { get; init; }
    public ProblemStatus? Status { get; init; }
    public int? ShipId { get; init; }
    public int? TerminalId { get; init; }
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}
