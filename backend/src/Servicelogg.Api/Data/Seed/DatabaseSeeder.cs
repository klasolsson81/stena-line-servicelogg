using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Seed;

// Runs on every start. Units, roles, users, passwords and departures are added when they are missing, so the
// departure window follows the clock. Problems, handover notes and passenger messages are seeded once, when a table
// is empty, and again from now when Seed:ResetDemoData is on.
public class DatabaseSeeder(
    AppDbContext db,
    UserManager<AppUser> userManager,
    TimeProvider timeProvider,
    IOptions<SeedOptions> options,
    ILogger<DatabaseSeeder> logger)
{
    private const string RouteName = "Göteborg–Frederikshavn";

    // A lock with one key never meets a lock with two keys, like the logins' (LoginLock), so any fixed number works.
    private const long SeedLockKey = 1;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow();
        var resetDemoData = options.Value.ResetDemoData;
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Two instances that start at the same time would both find a row missing and both insert it.
        // The lock makes the second wait until the first has committed, and is released with the transaction.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SeedLockKey})", cancellationToken);

        var units = await SeedUnitsAsync(cancellationToken);
        var users = await SeedUsersAsync(units, cancellationToken);
        await SetPasswordsAsync(users.Values);
        await SeedDeparturesAsync(units, now, cancellationToken);
        if (resetDemoData)
        {
            await DeleteDemoDataAsync(cancellationToken);
        }

        await SeedDemoDataAsync(units, users, now, cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (resetDemoData)
        {
            logger.LogWarning(
                "Seed:ResetDemoData is on: the demo data was deleted and seeded again from {Now:O}.", now);
        }
    }

    private async Task<SeededUnits> SeedUnitsAsync(CancellationToken cancellationToken)
    {
        var route = await db.Routes.FirstOrDefaultAsync(r => r.Name == RouteName, cancellationToken)
            ?? db.Routes.Add(new FerryRoute { Name = RouteName }).Entity;

        var ships = await db.Ships.ToListAsync(cancellationToken);
        Ship FindOrAddShip(string name) =>
            ships.FirstOrDefault(s => s.Name == name) ?? db.Ships.Add(new Ship { Name = name }).Entity;

        var terminals = await db.Terminals.ToListAsync(cancellationToken);
        Terminal FindOrAddTerminal(string name) =>
            terminals.FirstOrDefault(t => t.Name == name) ?? db.Terminals.Add(new Terminal { Name = name }).Entity;

        var units = new SeededUnits(
            route,
            FindOrAddShip("M/S Nordvind"),
            FindOrAddShip("M/S Sydvind"),
            FindOrAddTerminal("Terminal Göteborg"),
            FindOrAddTerminal("Terminal Frederikshavn"));

        await db.SaveChangesAsync(cancellationToken);
        return units;
    }

    // Identity looks users and roles up by their normalized names, so they are set here as UserManager would.
    private async Task<Dictionary<string, AppUser>> SeedUsersAsync(
        SeededUnits units, CancellationToken cancellationToken)
    {
        var roles = await db.Roles.ToListAsync(cancellationToken);
        foreach (var name in Roles.All.Where(name => roles.All(role => role.Name != name)))
        {
            roles.Add(db.Roles.Add(new IdentityRole(name) { NormalizedName = name.ToUpperInvariant() }).Entity);
        }

        var accounts = SeedAccounts.For(units);
        var normalizedEmails = accounts.Select(a => a.Email.ToUpperInvariant()).ToList();
        var users = await db.Users
            .Where(u => normalizedEmails.Contains(u.NormalizedEmail!))
            .ToDictionaryAsync(u => u.Email!, cancellationToken);

        foreach (var account in accounts.Where(a => !users.ContainsKey(a.Email)))
        {
            var user = new AppUser
            {
                UserName = account.Email,
                NormalizedUserName = account.Email.ToUpperInvariant(),
                Email = account.Email,
                NormalizedEmail = account.Email.ToUpperInvariant(),
                EmailConfirmed = true,
                LockoutEnabled = true,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                DisplayName = account.DisplayName,
                ShipId = account.Ship?.Id,
                TerminalId = account.Terminal?.Id,
            };
            db.Users.Add(user);
            db.UserRoles.Add(new IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = roles.Single(role => role.Name == account.Role).Id,
            });
            users.Add(account.Email, user);
        }

        await db.SaveChangesAsync(cancellationToken);
        return users;
    }

    // UserManager checks the password rules and hashes the password, so only the hash is stored. It saves through the
    // same AppDbContext, and so inside the seed's transaction. An account that already has a password keeps it.
    private async Task SetPasswordsAsync(IEnumerable<AppUser> users)
    {
        foreach (var user in users.Where(u => u.PasswordHash is null))
        {
            var result = await userManager.AddPasswordAsync(user, SeedAccounts.Password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"The seed could not set the password of {user.Email}: " +
                    string.Join(", ", result.Errors.Select(error => error.Code)));
            }
        }
    }

    private async Task SeedDeparturesAsync(SeededUnits units, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // M/S Nordvind starts the day in Göteborg and M/S Sydvind in Frederikshavn. Four crossings a day each.
        var schedule = DepartureSchedule.Build(now, units.Route,
        [
            new Timetable(units.Nordvind, "N", units.Gothenburg, units.Frederikshavn,
                [new(7, 30), new(12, 0), new(16, 30), new(21, 0)]),
            new Timetable(units.Sydvind, "S", units.Frederikshavn, units.Gothenburg,
                [new(9, 0), new(13, 30), new(18, 0), new(22, 30)]),
        ]);

        var codes = schedule.Select(d => d.Code).ToList();
        var existingCodes = await db.Departures
            .Where(d => codes.Contains(d.Code))
            .Select(d => d.Code)
            .ToHashSetAsync(cancellationToken);

        db.Departures.AddRange(schedule.Where(d => !existingCodes.Contains(d.Code)));
        await db.SaveChangesAsync(cancellationToken);
    }

    // No table refers to these three, so nothing else is deleted with them.
    private async Task DeleteDemoDataAsync(CancellationToken cancellationToken)
    {
        await db.PassengerMessages.ExecuteDeleteAsync(cancellationToken);
        await db.HandoverNotes.ExecuteDeleteAsync(cancellationToken);
        await db.Problems.ExecuteDeleteAsync(cancellationToken);
    }

    private async Task SeedDemoDataAsync(
        SeededUnits units, Dictionary<string, AppUser> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var seedProblems = !await db.Problems.AnyAsync(cancellationToken);
        var seedNotes = !await db.HandoverNotes.AnyAsync(cancellationToken);
        var seedMessages = !await db.PassengerMessages.AnyAsync(cancellationToken);
        if (!seedProblems && !seedNotes && !seedMessages)
        {
            return;
        }

        var until = now.AddDays(1);
        var departures = await db.Departures
            .Where(d => d.DepartsAt <= until)
            .OrderBy(d => d.DepartsAt)
            .ToListAsync(cancellationToken);
        var demo = new DemoData(now, units, users, departures);

        if (seedProblems)
        {
            db.Problems.AddRange(demo.Problems());
        }

        if (seedNotes)
        {
            db.HandoverNotes.AddRange(demo.HandoverNotes());
        }

        if (seedMessages)
        {
            db.PassengerMessages.AddRange(demo.PassengerMessages());
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
