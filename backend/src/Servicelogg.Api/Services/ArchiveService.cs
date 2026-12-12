using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class ArchiveService(IArchiveRepository archive) : IArchiveService
{
    public async Task<PagedResult<ProblemDto>> SearchAsync(ArchiveQuery query, CancellationToken cancellationToken)
    {
        await archive.SearchAsync(new ArchiveFilter(null, null, null, null, null, null, null), 0, 0, cancellationToken);
        return new PagedResult<ProblemDto>([], query.Page, query.PageSize, 0);
    }
}
