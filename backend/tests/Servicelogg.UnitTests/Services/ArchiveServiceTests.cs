using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;
using Servicelogg.Api.Services;
using Servicelogg.UnitTests.Repositories;

namespace Servicelogg.UnitTests.Services;

public class ArchiveServiceTests
{
    private readonly FakeArchiveRepository archive = new();

    // The first and the last day of the period are in it, whole days in UTC (AK-3.2.1).
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_period_runs_from_the_start_of_the_first_day_to_the_end_of_the_last_day_in_UTC()
    {
        await Service().SearchAsync(
            new ArchiveQuery { From = new DateOnly(2026, 11, 1), To = new DateOnly(2026, 11, 30) },
            TestContext.Current.CancellationToken);

        var filter = archive.AskedFilter!;
        Assert.Equal(new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), filter.ClosedFrom);
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), filter.ClosedBefore);
    }

    // The last day that a date can be has no next day to count to, so the period then has no end.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_period_that_ends_on_the_last_possible_day_has_no_end_and_is_not_an_error()
    {
        await Service().SearchAsync(
            new ArchiveQuery { To = DateOnly.MaxValue }, TestContext.Current.CancellationToken);

        Assert.Null(archive.AskedFilter!.ClosedBefore);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task Without_a_period_the_archive_has_no_limit_in_time()
    {
        await Service().SearchAsync(new ArchiveQuery(), TestContext.Current.CancellationToken);

        Assert.Null(archive.AskedFilter!.ClosedFrom);
        Assert.Null(archive.AskedFilter.ClosedBefore);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_filters_are_passed_on_as_they_are()
    {
        await Service().SearchAsync(
            new ArchiveQuery
            {
                Category = ProblemCategory.Cleaning,
                Status = ProblemStatus.CannotBeFixedOnboard,
                ShipId = 2,
            },
            TestContext.Current.CancellationToken);

        var filter = archive.AskedFilter!;
        Assert.Equal(
            (ProblemCategory.Cleaning, ProblemStatus.CannotBeFixedOnboard, 2, (int?)null),
            (filter.Category, filter.Status, filter.ShipId, filter.TerminalId));
    }

    [Theory]
    [InlineData("  hytt 3105 ", "hytt 3105")]
    [InlineData("   ", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_search_text_is_trimmed_and_blank_text_is_no_filter(string? text, string? expected)
    {
        await Service().SearchAsync(new ArchiveQuery { Q = text }, TestContext.Current.CancellationToken);

        Assert.Equal(expected, archive.AskedFilter!.Text);
    }

    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(2, 20, 20)]
    [InlineData(3, 50, 100)]
    [InlineData(4, 5, 15)]
    [Trait("Krav", "AK-3.2.1")]
    public async Task A_page_skips_the_pages_before_it(int page, int pageSize, int skip)
    {
        await Service().SearchAsync(
            new ArchiveQuery { Page = page, PageSize = pageSize }, TestContext.Current.CancellationToken);

        Assert.Equal((skip, pageSize), archive.AskedPage);
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task The_answer_has_the_problems_as_ProblemDto_with_the_page_and_the_total()
    {
        archive.Problems.Add(Closed("Hytt 3105", closingNote: "Rengjort ventilationen"));
        archive.TotalCount = 41;

        var result = await Service().SearchAsync(
            new ArchiveQuery { Page = 2, PageSize = 1 }, TestContext.Current.CancellationToken);

        Assert.Equal((2, 1, 41), (result.Page, result.PageSize, result.TotalCount));
        var item = Assert.Single(result.Items);
        Assert.Equal(("Hytt 3105", "Rengjort ventilationen", "M/S Nordvind"), (item.Location, item.ClosingNote, item.UnitName));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public async Task An_archive_without_matches_is_an_empty_page_and_not_an_error()
    {
        var result = await Service().SearchAsync(new ArchiveQuery(), TestContext.Current.CancellationToken);

        Assert.Empty(result.Items);
        Assert.Equal(0, result.TotalCount);
    }

    private ArchiveService Service() => new(archive);

    private static Problem Closed(string location, string closingNote) => new()
    {
        Id = Guid.NewGuid(),
        Ship = new Ship { Id = 1, Name = "M/S Nordvind" },
        ShipId = 1,
        Category = ProblemCategory.Cabin,
        Location = location,
        Description = "Beskrivning",
        Status = ProblemStatus.Fixed,
        ClosingNote = closingNote,
        CreatedById = "malin",
        CreatedBy = new AppUser { DisplayName = "Malin Lind" },
        CreatedAt = new DateTimeOffset(2025, 12, 1, 8, 0, 0, TimeSpan.Zero),
        ClosedBy = new AppUser { DisplayName = "Sara Ek" },
        ClosedAt = new DateTimeOffset(2025, 12, 1, 9, 30, 0, TimeSpan.Zero),
    };
}
