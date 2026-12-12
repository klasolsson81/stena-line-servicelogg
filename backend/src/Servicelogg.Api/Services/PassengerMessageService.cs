using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Repositories;

namespace Servicelogg.Api.Services;

public class PassengerMessageService(
    IPassengerMessageRepository messages, IDepartureRepository departures, TimeProvider timeProvider)
    : IPassengerMessageService
{
    // The current departure comes first and is the only one marked as current.
    public async Task<IReadOnlyList<ShipDepartureDto>> GetDeparturesAsync(
        CurrentUser user, CancellationToken cancellationToken)
    {
        var day = await departures.ListCurrentDayAsync(ShipOf(user), timeProvider.GetUtcNow(), cancellationToken);
        var byDeparture = (await messages.ListForDeparturesAsync([.. day.Select(d => d.Id)], cancellationToken))
            .ToLookup(m => m.DepartureId, PassengerMessageDto.From);

        return [.. day.Select((departure, index) =>
            ShipDepartureDto.Of(departure, isCurrent: index == 0, [.. byDeparture[departure.Id]]))];
    }

    // The server sets everything but the text: the departure from the path, the author from the token and the time
    // from the clock. A new message is never hidden (MB-2.3).
    public async Task<PassengerMessageResult> CreateAsync(
        CurrentUser user, int departureId, CreatePassengerMessageRequest request, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (await RefusalAsync(user, departureId, now, cancellationToken) is { } refusal)
        {
            return refusal;
        }

        // [ApiController] has validated the request, so the text is set.
        var message = new PassengerMessage
        {
            DepartureId = departureId,
            Text = request.Text!,
            CreatedById = user.Id,
            CreatedAt = now,
        };

        messages.Add(message);
        await messages.SaveChangesAsync(cancellationToken);
        return PassengerMessageResult.Done(await ReadAsync(message.Id, cancellationToken));
    }

    // Any visible message on the current departure, also one that another shift leader wrote (AK-3.3.2). The server
    // records who changed it and when (docs/hotmodell.md, G-1 Repudiation). A hidden message gives 404 like one that
    // does not exist, since a change would write over who hid it.
    public async Task<PassengerMessageResult> UpdateAsync(
        CurrentUser user,
        int departureId,
        Guid messageId,
        UpdatePassengerMessageRequest request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (await RefusalAsync(user, departureId, now, cancellationToken) is { } refusal)
        {
            return refusal;
        }

        var message = await messages.FindOnDepartureToChangeAsync(messageId, departureId, cancellationToken);
        if (message is null || message.IsHidden)
        {
            return PassengerMessageResult.NotFound;
        }

        // [ApiController] has validated the request, so the text is set.
        message.Text = request.Text!;
        message.ChangedById = user.Id;
        message.ChangedAt = now;
        await messages.SaveChangesAsync(cancellationToken);
        return PassengerMessageResult.Done(await ReadAsync(message.Id, cancellationToken));
    }

    // Nothing is deleted: the message stays as hidden, with who hid it and when. Hiding a hidden message changes nothing.
    public async Task<PassengerMessageResult> HideAsync(
        CurrentUser user, int departureId, Guid messageId, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        if (await RefusalAsync(user, departureId, now, cancellationToken) is { } refusal)
        {
            return refusal;
        }

        var message = await messages.FindOnDepartureToChangeAsync(messageId, departureId, cancellationToken);
        if (message is null)
        {
            return PassengerMessageResult.NotFound;
        }

        if (!message.IsHidden)
        {
            message.IsHidden = true;
            message.ChangedById = user.Id;
            message.ChangedAt = now;
            await messages.SaveChangesAsync(cancellationToken);
        }

        return PassengerMessageResult.Done();
    }

    private static int ShipOf(CurrentUser user) =>
        user.Unit is { Type: UnitType.Ship, Id: var shipId }
            ? shipId
            : throw new InvalidOperationException("The ShipShiftLeader policy lets only users on a ship in.");

    // Messages are written only on the ship's current departure. A departure on another ship gives the same 404 as one
    // that does not exist, so the answer does not tell that it exists. Another departure on the own ship gives 409.
    // Null when the departure is open for messages.
    private async Task<PassengerMessageResult?> RefusalAsync(
        CurrentUser user, int departureId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var shipId = ShipOf(user);
        if (await departures.FindShipIdAsync(departureId, cancellationToken) != shipId)
        {
            return PassengerMessageResult.NotFound;
        }

        return await departures.FindCurrentIdAsync(shipId, now, cancellationToken) == departureId
            ? null
            : PassengerMessageResult.Conflict;
    }

    private async Task<PassengerMessageDto> ReadAsync(Guid id, CancellationToken cancellationToken) =>
        PassengerMessageDto.From(await messages.FindAsync(id, cancellationToken)
            ?? throw new InvalidOperationException("A message is never deleted."));
}
