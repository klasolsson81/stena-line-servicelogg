using Servicelogg.Api.Domain;

namespace Servicelogg.UnitTests.Domain;

public class ProblemLocationTests
{
    // KF-12: the same place written with other case or with spaces around it is the same place.
    [Theory]
    [Trait("Krav", "AK-3.1.1")]
    [InlineData("Hytt 7312", "hytt 7312")]
    [InlineData("HYTT 7312", "hytt 7312")]
    [InlineData("  Hytt 7312 ", "hytt 7312")]
    [InlineData("\tHytt 7312\n", "hytt 7312")]
    [InlineData("CAFÉ DÄCK 7", "café däck 7")]
    [InlineData("Skylt Däck 7", "skylt däck 7")]
    public void Normalize_ignores_case_and_the_spaces_around_the_text(string location, string expected)
    {
        Assert.Equal(expected, ProblemLocation.Normalize(location));
    }

    // Only the ends are trimmed. Two places that differ inside are two places.
    [Theory]
    [Trait("Krav", "AK-3.1.1")]
    [InlineData("Hytt 7312", "Hytt 7313")]
    [InlineData("Hytt 7312", "Hytt  7312")]
    [InlineData("Däck 7", "Dack 7")]
    public void Normalize_keeps_places_that_differ_inside_apart(string first, string second)
    {
        Assert.NotEqual(ProblemLocation.Normalize(first), ProblemLocation.Normalize(second));
    }
}
