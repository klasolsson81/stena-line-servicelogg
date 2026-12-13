using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The four fields of the problem form, with the same rules when a problem is logged (CreateProblemRequest) and when it
// is corrected (UpdateProblemRequest). The unit, the departure, the creator, the status and the times are set by the
// server, so a field like role, shipId or status in the JSON is ignored (MB-2.3).
public abstract record ProblemFormRequest
{
    // Nullable, so that a missing value fails [Required] instead of becoming the enum's first value. A number, an
    // unknown name and a list like "Cabin, Other" already fail when EnumNameConverter reads the JSON. EnumDataType is
    // the rule for every enum in a request DTO (CONTRIBUTING, Validering).
    [Required, EnumDataType(typeof(ProblemCategory))]
    public ProblemCategory? Category { get; init; }

    // The text is trimmed when the JSON is read, so the length is checked without the spaces around it, and a text of
    // only spaces is empty and fails [Required] (AK-1.1.4).
    [Required, StringLength(100), NoControlCharacters]
    public string? Location { get; init => field = value?.Trim(); }

    [Required, EnumDataType(typeof(ProblemSeverity))]
    public ProblemSeverity? Severity { get; init; }

    [Required, StringLength(500), NoControlCharacters]
    public string? Description { get; init => field = value?.Trim(); }
}
