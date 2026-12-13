using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// PUT /api/problems/{id}/assignee: who is responsible for the problem, in free text (US-2.4). Nothing else is the
// client's to set, so a field like status or shipId in the JSON is ignored (MB-2.3).
public sealed record AssignProblemRequest
{
    // Trimmed when the JSON is read, as the fields of the form are, so that the length is counted without the spaces
    // and a name of only spaces is empty and fails [Required].
    [Required, StringLength(100), NoControlCharacters]
    public string? AssigneeName { get; init => field = value?.Trim(); }
}
