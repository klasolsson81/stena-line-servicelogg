using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Data.Seed;
using Servicelogg.Api.Domain;

namespace Servicelogg.IntegrationTests.Data.Seed;

// The API seeds the database every time it starts, so each start here is a new ApiFactory against the same database.
[Collection(DatabaseCollection.Name)]
public class DatabaseSeederTests(PostgresFixture postgres)
{
    [Fact]
    public async Task A_second_start_adds_no_rows()
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var first = new ApiFactory(database);
        var afterFirst = await CountRowsAsync(first);

        await using var second = new ApiFactory(database);
        var afterSecond = await CountRowsAsync(second);

        Assert.NotEqual(0, afterFirst.Problems);
        Assert.Equal(afterFirst, afterSecond);
    }

    [Fact]
    public async Task Two_starts_at_the_same_time_add_the_rows_once()
    {
        await using var alone = new ApiFactory(await postgres.CreateDatabaseAsync());
        var expected = await CountRowsAsync(alone);

        // Without the lock the starts only collide when their seeds overlap, so a single round could pass by chance.
        for (var round = 1; round <= 3; round++)
        {
            var database = await postgres.CreateDatabaseAsync();
            await using var first = new ApiFactory(database);
            await using var second = new ApiFactory(database);
            await Task.WhenAll(
                Task.Run(first.StartServer, TestContext.Current.CancellationToken),
                Task.Run(second.StartServer, TestContext.Current.CancellationToken));

            Assert.Equal(expected, await CountRowsAsync(first));
        }
    }

    [Fact]
    public async Task Without_ResetDemoData_a_later_start_keeps_the_demo_data()
    {
        var (before, after) = await StartAgainTwoDaysLaterAsync(resetDemoData: false);

        Assert.Equal(before.DemoDataTimes, after.DemoDataTimes);
    }

    [Fact]
    public async Task ResetDemoData_seeds_the_demo_data_again_from_the_fake_clock()
    {
        var (before, after) = await StartAgainTwoDaysLaterAsync(resetDemoData: true);

        Assert.Equal(before.DemoDataTimes.Select(time => time.AddDays(2)), after.DemoDataTimes);
    }

    [Fact]
    public async Task ResetDemoData_keeps_departures_users_and_roles()
    {
        var (before, after) = await StartAgainTwoDaysLaterAsync(resetDemoData: true);

        Assert.Subset(after.DepartureIds.ToHashSet(), before.DepartureIds.ToHashSet());
        Assert.Equal(before.UserIds, after.UserIds);
        Assert.Equal(before.RoleIds, after.RoleIds);
        Assert.Equal(before.UserRoles, after.UserRoles);
    }

    [Fact]
    public async Task Every_account_gets_the_password_stored_only_as_a_salted_hash()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());

        var hashes = await api.QueryDatabaseAsync(db =>
            db.Users.Select(u => u.PasswordHash).ToListAsync(TestContext.Current.CancellationToken));

        var hasher = new PasswordHasher<AppUser>();
        var anyUser = new AppUser { DisplayName = "" };
        Assert.Equal(10, hashes.Count);
        Assert.Distinct(hashes);
        Assert.All(hashes, hash =>
        {
            Assert.NotNull(hash);
            Assert.DoesNotContain(SeedAccounts.Password, hash);
            Assert.Equal(
                PasswordVerificationResult.Success, hasher.VerifyHashedPassword(anyUser, hash, SeedAccounts.Password));
        });
    }

    [Fact]
    public async Task ResetDemoData_that_is_not_true_or_false_stops_the_start()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync())
        {
            Settings = { ["Seed:ResetDemoData"] = "yes" },
        };

        var exception = Assert.Throws<InvalidOperationException>(api.StartServer);
        Assert.Contains("'Seed:ResetDemoData'", exception.Message);
    }

    private async Task<(Snapshot Before, Snapshot After)> StartAgainTwoDaysLaterAsync(bool resetDemoData)
    {
        var database = await postgres.CreateDatabaseAsync();
        await using var first = new ApiFactory(database);
        var before = await TakeSnapshotAsync(first);

        await using var later = new ApiFactory(database);
        later.Time.Advance(TimeSpan.FromDays(2));
        if (resetDemoData)
        {
            later.Settings["Seed:ResetDemoData"] = "true";
        }

        return (before, await TakeSnapshotAsync(later));
    }

    private static Task<RowCounts> CountRowsAsync(ApiFactory api) => api.QueryDatabaseAsync(async db => new RowCounts(
        await db.Routes.CountAsync(),
        await db.Ships.CountAsync(),
        await db.Terminals.CountAsync(),
        await db.Departures.CountAsync(),
        await db.Users.CountAsync(),
        await db.Roles.CountAsync(),
        await db.UserRoles.CountAsync(),
        await db.Problems.CountAsync(),
        await db.HandoverNotes.CountAsync(),
        await db.PassengerMessages.CountAsync()));

    private static Task<Snapshot> TakeSnapshotAsync(ApiFactory api) => api.QueryDatabaseAsync(async db => new Snapshot(
        await db.Departures.Select(d => d.Id).ToListAsync(),
        await db.Users.OrderBy(u => u.Id).Select(u => u.Id).ToListAsync(),
        await db.Roles.OrderBy(r => r.Id).Select(r => r.Id).ToListAsync(),
        await db.UserRoles
            .OrderBy(ur => ur.UserId).ThenBy(ur => ur.RoleId)
            .Select(ur => ur.UserId + " " + ur.RoleId)
            .ToListAsync(),
        [
            .. await db.Problems.OrderBy(p => p.CreatedAt).Select(p => p.CreatedAt).ToListAsync(),
            .. await db.HandoverNotes.OrderBy(n => n.CreatedAt).Select(n => n.CreatedAt).ToListAsync(),
            .. await db.PassengerMessages.OrderBy(m => m.CreatedAt).Select(m => m.CreatedAt).ToListAsync(),
        ]));

    private sealed record RowCounts(
        int Routes,
        int Ships,
        int Terminals,
        int Departures,
        int Users,
        int Roles,
        int UserRoles,
        int Problems,
        int HandoverNotes,
        int PassengerMessages);

    // The demo data is problems, handover notes and passenger messages, here as their times sorted per table.
    // A user role is written as the user's id and the role's id.
    private sealed record Snapshot(
        List<int> DepartureIds,
        List<string> UserIds,
        List<string> RoleIds,
        List<string> UserRoles,
        List<DateTimeOffset> DemoDataTimes);
}
