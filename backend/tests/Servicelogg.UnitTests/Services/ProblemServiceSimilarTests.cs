using Microsoft.Extensions.Time.Testing;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class ProblemServiceSimilarTests
{
    private const int ShipId = 1;
    private const int OtherShipId = 2;

    private static readonly Unit Ship = new(UnitType.Ship, ShipId);
    private static readonly CurrentUser Malin = new("malin", Roles.Staff, Ship);

    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 8, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();

    // The example in AK-1.4.1: the location in the form has spaces around it and another case.
    [Theory]
    [Trait("Krav", "AK-1.4.1")]
    [InlineData("  hytt 402 ")]
    [InlineData("HYTT 402")]
    [InlineData("Hytt 402")]
    public async Task An_open_problem_with_the_same_category_and_the_same_location_once_normalized_is_similar(
        string location)
    {
        var existing = Saved(ProblemCategory.Cabin, "Hytt 402");

        var similar = await GetSimilarAsync(ProblemCategory.Cabin, location);

        Assert.Equal([existing.Id], similar.Select(p => p.Id));
    }

    // The same rule as for the recurring problems, so that a place with åäö is not compared by its bytes.
    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task The_case_does_not_matter_for_letters_outside_ascii_either()
    {
        var existing = Saved(ProblemCategory.Cleaning, "Väntehallen Östra");

        var similar = await GetSimilarAsync(ProblemCategory.Cleaning, " VÄNTEHALLEN östra ");

        Assert.Equal([existing.Id], similar.Select(p => p.Id));
    }

    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task Another_category_or_another_location_is_not_similar()
    {
        Saved(ProblemCategory.Cabin, "Hytt 402");
        Saved(ProblemCategory.Cabin, "Hytt 4020");

        Assert.Empty(await GetSimilarAsync(ProblemCategory.Other, "Hytt 402"));
        Assert.Empty(await GetSimilarAsync(ProblemCategory.Cabin, "Hytt 40"));
    }

    [Fact]
    [Trait("Krav", "AK-1.4.1")]
    public async Task A_closed_problem_is_not_similar()
    {
        Saved(ProblemCategory.Cabin, "Hytt 402", ProblemStatus.Fixed);
        Saved(ProblemCategory.Cabin, "Hytt 402", ProblemStatus.CannotBeFixedOnboard);

        Assert.Empty(await GetSimilarAsync(ProblemCategory.Cabin, "Hytt 402"));
    }

    // A terminal has the same id as a ship, so a mix-up of the columns would show.
    [Fact]
    [Trait("Abuse", "MB-1.1")]
    public async Task A_problem_on_another_unit_is_not_similar()
    {
        Saved(ProblemCategory.Cabin, "Hytt 402", shipId: OtherShipId);
        Saved(ProblemCategory.Cabin, "Hytt 402", shipId: null, terminalId: ShipId);

        Assert.Empty(await GetSimilarAsync(ProblemCategory.Cabin, "Hytt 402"));
    }

    [Fact]
    public async Task The_oldest_similar_problem_comes_first()
    {
        var newer = Saved(ProblemCategory.Cabin, "Hytt 402", createdAt: At("08:00"));
        var older = Saved(ProblemCategory.Cabin, "hytt 402", createdAt: At("06:30"));

        var similar = await GetSimilarAsync(ProblemCategory.Cabin, "Hytt 402");

        Assert.Equal([older.Id, newer.Id], similar.Select(p => p.Id));
    }

    private Task<List<ProblemDto>> GetSimilarAsync(ProblemCategory category, string location) =>
        new ProblemService(problems, new FakeDepartureRepository(), new FakeUnitRepository(), time)
            .GetSimilarAsync(
                Malin,
                new SimilarProblemsQuery { Category = category, Location = location },
                TestContext.Current.CancellationToken);

    private DateTimeOffset At(string utcTime) =>
        new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero)
        + TimeOnly.Parse(utcTime, System.Globalization.CultureInfo.InvariantCulture).ToTimeSpan();

    private Problem Saved(
        ProblemCategory category,
        string location,
        ProblemStatus status = ProblemStatus.Open,
        int? shipId = ShipId,
        int? terminalId = null,
        DateTimeOffset? createdAt = null)
    {
        var problem = new Problem
        {
            Id = Guid.NewGuid(),
            ShipId = shipId,
            TerminalId = terminalId,
            ReportedDepartureId = shipId is null ? null : 101,
            Category = category,
            Location = location,
            Severity = ProblemSeverity.Medium,
            Description = "Kranen droppar",
            Status = status,
            CreatedById = "sara",
            CreatedAt = createdAt ?? At("07:00"),
        };
        problems.Saved.Add(problem);
        return problem;
    }
}
