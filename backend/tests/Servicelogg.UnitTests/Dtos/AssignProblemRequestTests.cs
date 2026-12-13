using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class AssignProblemRequestTests
{
    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public void A_name_is_valid()
    {
        Assert.Empty(Validate(new AssignProblemRequest { AssigneeName = "Tekniker – Jonas" }));
    }

    // Trimmed when the JSON is read, as for the fields of the form, so the length is counted without the spaces.
    [Fact]
    public void The_name_is_trimmed()
    {
        var request = new AssignProblemRequest { AssigneeName = "  Tekniker – Jonas \n" };

        Assert.Equal("Tekniker – Jonas", request.AssigneeName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void A_name_that_is_missing_or_only_blanks_is_invalid(string? name)
    {
        Assert.Equal(["AssigneeName"], Validate(new AssignProblemRequest { AssigneeName = name })
            .SelectMany(e => e.MemberNames));
    }

    [Theory]
    [InlineData("a\u0000b")]
    [InlineData("a\u0007b")]
    [InlineData("a\u007Fb")]
    [InlineData("a\u0085b")]
    [Trait("Abuse", "MB-6.1")]
    public void A_name_with_a_control_character_is_invalid(string name)
    {
        Assert.Equal(["AssigneeName"], Validate(new AssignProblemRequest { AssigneeName = name })
            .SelectMany(e => e.MemberNames));
    }

    [Fact]
    public void A_name_of_100_characters_is_valid_and_101_is_not()
    {
        Assert.Empty(Validate(new AssignProblemRequest { AssigneeName = new string('a', 100) }));
        Assert.Equal(["AssigneeName"], Validate(new AssignProblemRequest { AssigneeName = new string('a', 101) })
            .SelectMany(e => e.MemberNames));
    }

    private static List<ValidationResult> Validate(AssignProblemRequest request)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);
        return results;
    }
}
