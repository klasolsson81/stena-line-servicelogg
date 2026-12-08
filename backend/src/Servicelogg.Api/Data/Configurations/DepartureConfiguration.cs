using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Configurations;

public class DepartureConfiguration : IEntityTypeConfiguration<Departure>
{
    public void Configure(EntityTypeBuilder<Departure> builder)
    {
        builder.Property(d => d.Code).HasMaxLength(20);
        builder.HasIndex(d => d.Code).IsUnique();

        // The ship's current departure is its first departure that has not arrived.
        builder.HasIndex(d => new { d.ShipId, d.ArrivesAt });

        builder.HasOne(d => d.Route).WithMany().HasForeignKey(d => d.RouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.Ship).WithMany().HasForeignKey(d => d.ShipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.FromTerminal).WithMany().HasForeignKey(d => d.FromTerminalId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(d => d.ToTerminal).WithMany().HasForeignKey(d => d.ToTerminalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
