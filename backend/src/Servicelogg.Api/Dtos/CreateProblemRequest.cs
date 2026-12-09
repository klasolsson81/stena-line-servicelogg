using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// Only the four fields of the form. The unit, the departure, the creator, the status and the times are set by the
// server, so a field like role, shipId or status in the JSON is ignored (MB-2.3).
public sealed record CreateProblemRequest
{
    // Nullable, so that a missing value fails [Required] instead of becoming the enum's first value. A number, an
    // unknown name and a list like "Cabin, Other" already fail when EnumNameConverter reads the JSON. EnumDataType is
    // the rule for every enum in a request DTO (CONTRIBUTING, Validering).
    [Required, EnumDataType(typeof(ProblemCategory))]
    public ProblemCategory? Category { get; init; }

    // The text is trimmed when the JSON is read, so the length is checked without the spaces around it, and a text of
    // only spaces is empty and fails [Required] (AK-1.1.4).
    [Required, StringLength(100)]
    public string? Location { get; init => field = value?.Trim(); }

    [Required, EnumDataType(typeof(ProblemSeverity))]
    public ProblemSeverity? Severity { get; init; }

    [Required, StringLength(500)]
    public string? Description { get; init => field = value?.Trim(); }
}
