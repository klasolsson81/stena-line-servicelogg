using System.ComponentModel.DataAnnotations;

namespace Servicelogg.Api.Dtos;

// The only thing the client says: which ship. The role and the period are not the client's to choose.
public sealed record RecurringProblemsQuery
{
    // Nullable, so that a missing shipId fails [Required] instead of becoming 0.
    [Required, Range(1, int.MaxValue)]
    public int? ShipId { get; init; }
}
