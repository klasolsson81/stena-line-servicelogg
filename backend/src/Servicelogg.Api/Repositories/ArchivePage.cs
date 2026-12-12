using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Repositories;

public record ArchivePage(IReadOnlyList<Problem> Problems, int TotalCount);
