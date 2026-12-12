using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Dtos;

// The two fields of the form that decide whether a problem is similar to an open one (UC-1.A3), with the same rules as
// in the form. The unit comes from the token, not from the query, so a shipId in the query is ignored (MB-1.3).
public sealed record SimilarProblemsQuery
{
    // Nullable, so that a missing category fails [Required]. EnumNameBinder accepts one of the enum's names and
    // nothing else, as EnumNameConverter does for the JSON of the form.
    [Required, ModelBinder(typeof(EnumNameBinder<ProblemCategory>))]
    public ProblemCategory? Category { get; init; }

    // Trimmed when the query is read, so that the length is counted without the spaces and a place of only spaces is
    // missing (AK-1.1.4).
    [Required, StringLength(100)]
    public string? Location { get; init => field = value?.Trim(); }
}
