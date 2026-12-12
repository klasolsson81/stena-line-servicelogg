using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Configurations;

public class ProblemConfiguration : IEntityTypeConfiguration<Problem>
{
    public void Configure(EntityTypeBuilder<Problem> builder)
    {
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Problems_OneOwner", """("ShipId" IS NULL) <> ("TerminalId" IS NULL)""");
            table.HasCheckConstraint(
                "CK_Problems_ReportedDepartureOnlyOnboard",
                """("ShipId" IS NULL) = ("ReportedDepartureId" IS NULL)""");
        });

        builder.Property(p => p.Category).HasConversion<string>().HasMaxLength(32);
        builder.Property(p => p.Severity).HasConversion<string>().HasMaxLength(32);
        // A concurrency token: EF Core saves a change only WHERE the status is still the one it read. A problem that was
        // closed after it was read is then not changed, and SaveIfStillOpenAsync tells (#120).
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(32).IsConcurrencyToken();
        builder.Property(p => p.Location).HasMaxLength(100);
        builder.Property(p => p.Description).HasMaxLength(500);
        builder.Property(p => p.ClosingNote).HasMaxLength(500);
        builder.Property(p => p.AssigneeName).HasMaxLength(100);

        builder.HasOne(p => p.Ship).WithMany().HasForeignKey(p => p.ShipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Terminal).WithMany().HasForeignKey(p => p.TerminalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.ReportedDeparture).WithMany().HasForeignKey(p => p.ReportedDepartureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.ResolvedDeparture).WithMany().HasForeignKey(p => p.ResolvedDepartureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.CreatedBy).WithMany().HasForeignKey(p => p.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.ClosedBy).WithMany().HasForeignKey(p => p.ClosedById).OnDelete(DeleteBehavior.Restrict);
    }
}
