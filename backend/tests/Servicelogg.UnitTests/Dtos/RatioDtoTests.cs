using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class RatioDtoTests
{
    // A share that falls exactly between two decimals is rounded up, as on paper, and not to the even decimal: 1 of 16
    // is 6.25 %, which is 6.3.
    [Theory]
    [Trait("Krav", "M-1")]
    [InlineData(1, 16, 6.3)]
    [InlineData(1, 3, 33.3)]
    [InlineData(2, 3, 66.7)]
    [InlineData(5, 8, 62.5)]
    [InlineData(0, 4, 0.0)]
    [InlineData(4, 4, 100.0)]
    public void The_percent_has_one_decimal(int count, int total, double expected)
    {
        var ratio = new RatioDto(count, total);

        Assert.Equal((expected, false), (ratio.Percent, ratio.NoDataYet));
    }

    [Fact]
    [Trait("Krav", "M-1")]
    public void Without_a_total_the_percent_is_null_and_the_answer_is_no_data_yet()
    {
        var ratio = new RatioDto(0, 0);

        Assert.Equal((null, true), (ratio.Percent, ratio.NoDataYet));
    }
}
