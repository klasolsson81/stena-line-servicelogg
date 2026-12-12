using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class HandoverNoteServiceTests
{
    private const int ShipId = 1;
    private const int TerminalId = 1;

    private static readonly CreateHandoverNoteRequest Request = new() { Text = "Tekniker bokad till hamnuppehållet" };

    // 09:00 in Stockholm.
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeHandoverNoteRepository notes = new();

    [Fact]
    [Trait("Krav", "AK-2.2.2")]
    public async Task A_note_on_a_ship_gets_the_ship_the_author_and_the_time_from_the_token_and_the_clock()
    {
        var user = new CurrentUser("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));

        var created = await Service().CreateAsync(user, Request, TestContext.Current.CancellationToken);

        var note = Assert.Single(notes.Saved);
        Assert.Equal(
            (ShipId, null, "henrik", time.GetUtcNow(), "Tekniker bokad till hamnuppehållet"),
            (note.ShipId, note.TerminalId, note.CreatedById, note.CreatedAt, note.Text));
        Assert.Equal(
            new HandoverNoteDto(note.Id, note.Text, "Namn på henrik", time.GetUtcNow()), created);
    }

    // The terminal has the same id as the ship, so a mix-up of the columns would show.
    [Fact]
    [Trait("Krav", "AK-2.2.3")]
    public async Task A_note_in_a_terminal_gets_the_terminal_and_no_ship()
    {
        var user = new CurrentUser("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, TerminalId));

        await Service().CreateAsync(user, Request, TestContext.Current.CancellationToken);

        var note = Assert.Single(notes.Saved);
        Assert.Equal((null, TerminalId), (note.ShipId, note.TerminalId));
    }

    [Fact]
    public async Task A_user_without_a_unit_cannot_write_a_note()
    {
        var routeManager = new CurrentUser("eva", Roles.RouteManager, null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Service().CreateAsync(routeManager, Request, TestContext.Current.CancellationToken));

        Assert.Empty(notes.Saved);
    }

    [Fact]
    [Trait("Krav", "AK-2.2.2")]
    public async Task The_latest_note_is_the_newest_note_of_the_unit_and_not_of_the_unit_with_the_same_id()
    {
        notes.Units.AddRange([new Unit(UnitType.Ship, ShipId), new Unit(UnitType.Terminal, TerminalId)]);
        var shipLeader = new CurrentUser("henrik", Roles.ShiftLeader, new Unit(UnitType.Ship, ShipId));
        var terminalLeader = new CurrentUser("karin", Roles.ShiftLeader, new Unit(UnitType.Terminal, TerminalId));
        var service = Service();
        await service.CreateAsync(shipLeader, new() { Text = "Gammal" }, TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromHours(1));
        await service.CreateAsync(shipLeader, new() { Text = "Ny" }, TestContext.Current.CancellationToken);
        time.Advance(TimeSpan.FromHours(1));
        await service.CreateAsync(terminalLeader, new() { Text = "Terminal" }, TestContext.Current.CancellationToken);

        var latest = await service.GetLatestAsync(
            new Unit(UnitType.Ship, ShipId), TestContext.Current.CancellationToken);

        Assert.True(latest.UnitExists);
        Assert.Equal("Ny", latest.Note?.Text);
    }

    [Fact]
    [Trait("Krav", "AK-1.2.3")]
    public async Task A_unit_without_a_note_exists_but_has_no_note()
    {
        notes.Units.Add(new Unit(UnitType.Terminal, TerminalId));

        var latest = await Service().GetLatestAsync(
            new Unit(UnitType.Terminal, TerminalId), TestContext.Current.CancellationToken);

        Assert.Equal(new LatestHandoverNote(true, null), latest);
    }

    [Fact]
    public async Task An_unknown_unit_is_not_found()
    {
        var latest = await Service().GetLatestAsync(
            new Unit(UnitType.Ship, 999), TestContext.Current.CancellationToken);

        Assert.Equal(new LatestHandoverNote(false, null), latest);
    }

    private HandoverNoteService Service() => new(notes, time);
}
