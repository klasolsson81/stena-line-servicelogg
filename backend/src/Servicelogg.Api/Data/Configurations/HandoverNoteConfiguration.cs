using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Servicelogg.Api.Domain;

namespace Servicelogg.Api.Data.Configurations;

public class HandoverNoteConfiguration : IEntityTypeConfiguration<HandoverNote>
{
    public void Configure(EntityTypeBuilder<HandoverNote> builder)
    {
        builder.ToTable(table =>
            table.HasCheckConstraint("CK_HandoverNotes_OneUnit", """("ShipId" IS NULL) <> ("TerminalId" IS NULL)"""));

        builder.Property(n => n.Text).HasMaxLength(1000);

        builder.HasOne(n => n.Ship).WithMany().HasForeignKey(n => n.ShipId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Terminal).WithMany().HasForeignKey(n => n.TerminalId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.CreatedBy).WithMany().HasForeignKey(n => n.CreatedById)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
