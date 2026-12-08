using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Configurations;

public class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        // Route managers have no unit. Everybody else works on one ship or in one terminal.
        builder.ToTable(table =>
            table.HasCheckConstraint("CK_AspNetUsers_AtMostOneUnit", """("ShipId" IS NULL OR "TerminalId" IS NULL)"""));

        builder.Property(u => u.DisplayName).HasMaxLength(100);

        builder.HasOne(u => u.Ship).WithMany().HasForeignKey(u => u.ShipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(u => u.Terminal).WithMany().HasForeignKey(u => u.TerminalId).OnDelete(DeleteBehavior.Restrict);
    }
}
