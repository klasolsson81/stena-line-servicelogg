using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class HandoverNoteService(IHandoverNoteRepository notes, TimeProvider timeProvider) : IHandoverNoteService
{
    public Task<HandoverNoteDto> CreateAsync(
        CurrentUser user, CreateHandoverNoteRequest request, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<LatestHandoverNote> GetLatestAsync(Unit unit, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
