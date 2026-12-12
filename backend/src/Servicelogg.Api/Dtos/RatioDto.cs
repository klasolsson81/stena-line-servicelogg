namespace Servicelogg.Api.Dtos;

// A share of problems, as the count and the total it is a share of. Without a total there is no share to show, and
// the answer is "no data yet" with a null percent, never 0 %. A client tells the two apart with NoDataYet (#16).
public sealed record RatioDto(int Count, int Total)
{
    public bool NoDataYet => Total == 0;

    public double? Percent => NoDataYet ? null : Math.Round(100.0 * Count / Total, 1, MidpointRounding.AwayFromZero);
}
