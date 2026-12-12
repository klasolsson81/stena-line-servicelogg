namespace Servicelogg.Api.Dtos;

// M-2: the repeated reports of the combinations that recurred in the 30 days before the period of the measures,
// compared with the same combinations in the period. PreviousFrom is the start of the earlier period, which ends where
// the period of the measures starts.
public sealed record RecurrenceDto(
    DateTimeOffset PreviousFrom, ReductionDto Reduction, IReadOnlyList<ShipRecurrenceDto> Ships);

// One ship. RecurringCombinations is how many combinations of category and place that were reported at least twice on
// the ship in the earlier period, and RecurringCombinationsNow how many in the period. TopFiveReports is the number of
// reports in the ship's top five list of the period.
public sealed record ShipRecurrenceDto(
    int ShipId,
    string ShipName,
    int RecurringCombinations,
    ReductionDto Reduction,
    int RecurringCombinationsNow,
    int TopFiveReports);
