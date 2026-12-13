using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// What the shift leader chooses when a problem is closed. The closer, the time and the departure are set by the
// server, so a field like closedById in the JSON is ignored (MB-2.3).
public sealed record CloseProblemRequest
{
    // Nullable, so that a missing value fails [Required]. Open is a status but not a closed one (AK-2.1.2).
    [Required, AllowedValues(ProblemStatus.Fixed, ProblemStatus.CannotBeFixedOnboard)]
    public ProblemStatus? Status { get; init; }

    // Trimmed when the JSON is read, so that StringLength counts the note without blanks around it and the note is
    // saved trimmed. [Required] refuses a note of only blanks also without it (AK-2.1.3).
    [Required, StringLength(500), NoControlCharacters]
    public string? ClosingNote { get; init => field = value?.Trim(); }
}
