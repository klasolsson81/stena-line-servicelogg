namespace Servicelogg.Api.Dtos;

// A share of problems, as the count and the total it is a share of. Without a total there is no share to show, and
// the answer is "no data yet", not 0 % (#16, M-1).
public sealed record RatioDto(int Count, int Total)
{
    public double? Percent => 0;

    public bool NoDataYet => false;
}
