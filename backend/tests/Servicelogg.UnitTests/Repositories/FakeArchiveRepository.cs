using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;

namespace Servicelogg.UnitTests.Repositories;

// Answers with the problems in a list, and keeps what the service asked for.
public class FakeArchiveRepository : IArchiveRepository
{
    public List<Problem> Problems { get; } = [];

    public int TotalCount { get; set; }

    public ArchiveFilter? AskedFilter { get; private set; }

    public (int Skip, int Take)? AskedPage { get; private set; }

    public Task<ArchivePage> SearchAsync(ArchiveFilter filter, int skip, int take, CancellationToken cancellationToken)
    {
        AskedFilter = filter;
        AskedPage = (skip, take);
        return Task.FromResult(new ArchivePage(Problems, TotalCount));
    }
}
