namespace Servicelogg.Api.Dtos;

// How much a count fell from one period to the next: Before in the earlier period, Now in the later one. Without
// anything in the earlier period there is nothing to compare with, and the answer is "no data yet", not 0 %. A rise
// is a negative percent (#16, M-2).
public sealed record ReductionDto(int Before, int Now)
{
    public bool NoDataYet => Before == 0;

    public double? Percent =>
        NoDataYet ? null : Math.Round(100.0 * (Before - Now) / Before, 1, MidpointRounding.AwayFromZero);
}
