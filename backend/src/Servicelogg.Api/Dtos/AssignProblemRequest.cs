namespace Servicelogg.Api.Dtos;

// PUT /api/problems/{id}/assignee: who is responsible for the problem (US-2.4).
public sealed record AssignProblemRequest
{
    public string? AssigneeName { get; init; }
}
