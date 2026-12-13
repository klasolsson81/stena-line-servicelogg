using Servicelogg.Api.Domain;

namespace Servicelogg.UnitTests.Domain;

public class ProblemAssignTests
{
    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public void Assign_sets_the_name_and_leaves_the_status()
    {
        var problem = OpenProblem();

        problem.Assign("Tekniker – Jonas");

        Assert.Equal(("Tekniker – Jonas", ProblemStatus.Open), (problem.AssigneeName, problem.Status));
    }

    [Fact]
    [Trait("Krav", "AK-2.4.1")]
    public void Assign_replaces_an_earlier_assignee()
    {
        var problem = OpenProblem();
        problem.Assign("Tekniker – Jonas");

        problem.Assign("Tekniker – Nils");

        Assert.Equal("Tekniker – Nils", problem.AssigneeName);
    }

    [Fact]
    public void A_closed_problem_is_not_assigned()
    {
        var problem = OpenProblem();
        problem.Close(ProblemStatus.Fixed, "Bytt säkring", "henrik", DateTimeOffset.UnixEpoch, resolvedDepartureId: null);

        Assert.Throws<InvalidOperationException>(() => problem.Assign("Tekniker – Jonas"));
        Assert.Null(problem.AssigneeName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_name_of_only_blanks_is_not_an_assignee(string name)
    {
        var problem = OpenProblem();

        Assert.Throws<ArgumentException>(() => problem.Assign(name));
        Assert.Null(problem.AssigneeName);
    }

    private static Problem OpenProblem() => new()
    {
        Location = "Hytt 402",
        Description = "Kranen droppar",
        CreatedById = "sara",
        Status = ProblemStatus.Open,
    };
}
