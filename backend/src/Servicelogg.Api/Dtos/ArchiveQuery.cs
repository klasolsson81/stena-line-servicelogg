using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// What the route manager filters the archive on. Nothing here says who asks or what they may see: the role comes
// from the token and the policy on the route.
public sealed record ArchiveQuery : IValidatableObject
{
    // The highest page, so that the page and the page size cannot overflow the skip count.
    public const int MaxPage = 1_000_000;
    public const int MaxPageSize = 50;
    public const int DefaultPageSize = 20;

    // Searched in the place, the description and the closing note.
    [MaxLength(100)]
    public string? Q { get; init; }

    [ModelBinder(typeof(EnumNameBinder<ProblemCategory>))]
    public ProblemCategory? Category { get; init; }

    // Fixed or CannotBeFixedOnboard. Without it both are in the archive.
    [ModelBinder(typeof(ClosedStatusBinder))]
    public ProblemStatus? Status { get; init; }

    [Range(1, int.MaxValue)]
    public int? ShipId { get; init; }

    [Range(1, int.MaxValue)]
    public int? TerminalId { get; init; }

    // Whole days in UTC, and both of them are in the period. They apply to when the problem was closed.
    public DateOnly? From { get; init; }

    public DateOnly? To { get; init; }

    [Range(1, MaxPage)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Postgres refuses the NUL character in text, which would be a 500, and a control character is never
        // something to search for.
        if (Q is not null && Q.Any(char.IsControl))
        {
            yield return new("The search text must not contain control characters.", [nameof(Q)]);
        }

        if (Status == ProblemStatus.Open)
        {
            yield return new("Open problems are not in the archive.", [nameof(Status)]);
        }

        // A problem belongs to a ship or to a terminal, so both at once can never match.
        if (ShipId is not null && TerminalId is not null)
        {
            yield return new("Filter on a ship or on a terminal, not both.", [nameof(TerminalId)]);
        }

        if (From > To)
        {
            yield return new("To must not be before From.", [nameof(To)]);
        }
    }
}
