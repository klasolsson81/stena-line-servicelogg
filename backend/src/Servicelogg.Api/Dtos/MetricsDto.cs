namespace Servicelogg.Api.Dtos;

// The measures of docs/06 (Mätvärden), counted over the problems logged from From to To.
public sealed record MetricsDto(
    DateTimeOffset From,
    DateTimeOffset To,
    RatioDto FixedWithinShift,
    RatioDto HighOpenOverShift,
    RecurrenceDto RecurringProblems);
