using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public record ArchiveFilter(
    string? Text,
    ProblemCategory? Category,
    ProblemStatus? Status,
    int? ShipId,
    int? TerminalId,
    DateTimeOffset? ClosedFrom,
    DateTimeOffset? ClosedBefore);
