using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Configurations;

public class PassengerMessageConfiguration : IEntityTypeConfiguration<PassengerMessage>
{
    public void Configure(EntityTypeBuilder<PassengerMessage> builder)
    {
        builder.Property(m => m.Text).HasMaxLength(200);

        builder.HasOne(m => m.Departure).WithMany().HasForeignKey(m => m.DepartureId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.CreatedBy).WithMany().HasForeignKey(m => m.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(m => m.ChangedBy).WithMany().HasForeignKey(m => m.ChangedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
