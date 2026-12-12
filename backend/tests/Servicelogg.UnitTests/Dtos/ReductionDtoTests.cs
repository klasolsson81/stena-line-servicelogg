using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class ReductionDtoTests
{
    [Theory]
    [Trait("Krav", "M-2")]
    [InlineData(4, 2, 50.0)]
    [InlineData(3, 2, 33.3)]
    [InlineData(16, 15, 6.3)]
    [InlineData(4, 4, 0.0)]
    [InlineData(4, 0, 100.0)]
    [InlineData(2, 3, -50.0)]
    public void The_percent_is_the_fall_from_before_to_now_with_one_decimal(int before, int now, double expected)
    {
        var reduction = new ReductionDto(before, now);

        Assert.Equal((expected, false), (reduction.Percent, reduction.NoDataYet));
    }

    // Nothing to compare with is no data, which is not the same as a fall of 0 %.
    [Theory]
    [Trait("Krav", "M-2")]
    [InlineData(0, 0)]
    [InlineData(0, 5)]
    public void Without_anything_before_the_percent_is_null_and_the_answer_is_no_data_yet(int before, int now)
    {
        var reduction = new ReductionDto(before, now);

        Assert.Equal((null, true), (reduction.Percent, reduction.NoDataYet));
    }
}
