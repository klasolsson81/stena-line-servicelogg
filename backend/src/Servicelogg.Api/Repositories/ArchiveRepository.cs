namespace Servicelogg.Api.Repositories;

public class ArchiveRepository : IArchiveRepository
{
    public Task<ArchivePage> SearchAsync(
        ArchiveFilter filter, int skip, int take, CancellationToken cancellationToken) =>
        Task.FromResult(new ArchivePage([], 0));
}
