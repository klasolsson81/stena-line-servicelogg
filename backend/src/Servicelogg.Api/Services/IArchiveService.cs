using Servicelogg.Api.Dtos;

namespace Servicelogg.Api.Services;

public interface IArchiveService
{
    Task<PagedResult<ProblemDto>> SearchAsync(ArchiveQuery query, CancellationToken cancellationToken);
}
