using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

// What the ranking of recurring problems reads of a problem, and no more: not the description, the closing note or
// the people.
public record ProblemOccurrence(
    Guid Id, ProblemCategory Category, string Location, ProblemStatus Status, DateTimeOffset CreatedAt);
