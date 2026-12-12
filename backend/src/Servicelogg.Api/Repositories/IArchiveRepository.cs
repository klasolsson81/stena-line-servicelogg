namespace Servicelogg.Api.Repositories;

public interface IArchiveRepository
{
    Task<ArchivePage> SearchAsync(ArchiveFilter filter, int skip, int take, CancellationToken cancellationToken);
}
