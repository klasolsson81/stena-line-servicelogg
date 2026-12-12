namespace Servicelogg.Api.Dtos;

// PUT /api/problems/{id}: the same four fields and rules as when the problem was logged. The status changes only
// when a shift leader closes the problem.
public sealed record UpdateProblemRequest : ProblemFormRequest;
