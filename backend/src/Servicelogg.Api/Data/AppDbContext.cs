using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<FerryRoute> Routes => Set<FerryRoute>();
    public DbSet<Ship> Ships => Set<Ship>();
    public DbSet<Terminal> Terminals => Set<Terminal>();
    public DbSet<Departure> Departures => Set<Departure>();
    public DbSet<Problem> Problems => Set<Problem>();
    public DbSet<HandoverNote> HandoverNotes => Set<HandoverNote>();
    public DbSet<PassengerMessage> PassengerMessages => Set<PassengerMessage>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
