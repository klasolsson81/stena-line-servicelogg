using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class RecurringProblemServiceTests
{
    private const int Nordvind = 1;
    private const int Sydvind = 2;

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeRecurringProblemRepository problems = new();

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task A_ship_that_does_not_exist_gives_null_so_that_the_endpoint_answers_404()
    {
        var top = await Service().GetTopFiveAsync(99, TestContext.Current.CancellationToken);

        Assert.Null(top);
    }

    // AK-3.1.3: a ship without recurring problems is not an error, and the list is empty.
    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public async Task A_ship_without_problems_gives_an_empty_list()
    {
        problems.Ships.Add(Nordvind);

        var top = await Service().GetTopFiveAsync(Nordvind, TestContext.Current.CancellationToken);

        Assert.NotNull(top);
        Assert.Empty(top);
    }

    // AK-3.1.1: the window is the last 30 days from the API's time, and it moves with the clock.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task The_window_is_the_30_days_before_the_time_of_the_clock()
    {
        problems.Ships.Add(Nordvind);

        await Service().GetTopFiveAsync(Nordvind, TestContext.Current.CancellationToken);
        Assert.Equal(time.GetUtcNow() - TimeSpan.FromDays(30), problems.AskedSince);

        time.Advance(TimeSpan.FromDays(3));
        await Service().GetTopFiveAsync(Nordvind, TestContext.Current.CancellationToken);
        Assert.Equal(new DateTimeOffset(2026, 11, 13, 8, 0, 0, TimeSpan.Zero), problems.AskedSince);
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task A_problem_from_31_days_ago_is_outside_the_window_and_one_from_30_days_ago_is_inside()
    {
        problems.Ships.Add(Nordvind);
        problems.Problems.AddRange(
        [
            OnShip(Nordvind, daysAgo: 1),
            OnShip(Nordvind, daysAgo: 30),
            OnShip(Nordvind, daysAgo: 31),
        ]);

        var top = await Service().GetTopFiveAsync(Nordvind, TestContext.Current.CancellationToken);

        Assert.Equal(2, Assert.Single(top!).Count);
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public async Task Only_the_problems_of_the_asked_ship_are_counted()
    {
        problems.Ships.UnionWith([Nordvind, Sydvind]);
        problems.Problems.AddRange(
        [
            OnShip(Nordvind, daysAgo: 1),
            OnShip(Nordvind, daysAgo: 2),
            OnShip(Sydvind, daysAgo: 3),
            OnShip(Sydvind, daysAgo: 4),
            OnShip(Sydvind, daysAgo: 5),
        ]);

        var top = await Service().GetTopFiveAsync(Sydvind, TestContext.Current.CancellationToken);

        Assert.Equal(3, Assert.Single(top!).Count);
    }

    private RecurringProblemService Service() => new(problems, time);

    private Problem OnShip(int shipId, int daysAgo) => new()
    {
        Id = Guid.NewGuid(),
        ShipId = shipId,
        Category = ProblemCategory.Cabin,
        Location = "Hytt 402",
        Description = "Kranen droppar",
        CreatedById = "malin",
        CreatedAt = time.GetUtcNow().AddDays(-daysAgo),
    };
}
