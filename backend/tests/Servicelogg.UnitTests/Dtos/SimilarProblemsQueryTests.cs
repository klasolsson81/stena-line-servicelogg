using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class SimilarProblemsQueryTests
{
    [Fact]
    public void A_category_and_a_location_are_valid()
    {
        Assert.Empty(Validate(new SimilarProblemsQuery { Category = ProblemCategory.Cabin, Location = "Hytt 402" }));
    }

    // The spaces around the location are cut off when the query is read, as for the form (AK-1.1.4), so a location of
    // only spaces is missing and the length is counted without them.
    [Fact]
    public void The_location_is_trimmed()
    {
        var query = new SimilarProblemsQuery { Category = ProblemCategory.Cabin, Location = "  Hytt 402 " };

        Assert.Equal("Hytt 402", query.Location);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_location_that_is_missing_or_only_blanks_is_invalid(string? location)
    {
        var errors = Validate(new SimilarProblemsQuery { Category = ProblemCategory.Cabin, Location = location });

        Assert.Equal(["Location"], errors.SelectMany(e => e.MemberNames));
    }

    [Fact]
    public void A_location_over_100_characters_is_invalid()
    {
        var query = new SimilarProblemsQuery { Category = ProblemCategory.Cabin, Location = new string('a', 101) };

        Assert.Equal(["Location"], Validate(query).SelectMany(e => e.MemberNames));
    }

    [Fact]
    public void A_missing_category_is_invalid()
    {
        var query = new SimilarProblemsQuery { Location = "Hytt 402" };

        Assert.Equal(["Category"], Validate(query).SelectMany(e => e.MemberNames));
    }

    private static List<ValidationResult> Validate(SimilarProblemsQuery query)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(query, new ValidationContext(query), results, validateAllProperties: true);
        return results;
    }
}
