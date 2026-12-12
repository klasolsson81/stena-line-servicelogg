using Servicelogg.Api.Domain;
using Servicelogg.Api.Repositories;
using Servicelogg.Api.Services;

namespace Servicelogg.UnitTests.Domain;

public class RecurringProblemRankingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public void Nothing_is_recurring_without_problems()
    {
        Assert.Empty(RecurringProblemRanking.TopFive([]));
    }

    // AK-3.1.3: a combination is recurring from two problems, so one problem is not.
    [Fact]
    [Trait("Krav", "AK-3.1.3")]
    public void A_combination_that_occurred_once_is_not_recurring()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 1),
            Reported(ProblemCategory.Cabin, "Hytt 403", daysAgo: 2),
            Reported(ProblemCategory.Cleaning, "Hytt 402", daysAgo: 3),
        ]);

        Assert.Empty(top);
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public void A_combination_from_two_problems_is_recurring_with_its_count()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 1),
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 5),
        ]);

        var recurring = Assert.Single(top);
        Assert.Equal((ProblemCategory.Cabin, "Hytt 402", 2), (recurring.Category, recurring.Location, recurring.Count));
    }

    // KF-12: the places are compared normalized, and the group shows the spelling of the last report.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public void Places_that_differ_in_case_or_in_spaces_around_the_text_are_one_group_that_shows_the_last_spelling()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "HYTT 7312", daysAgo: 9),
            Reported(ProblemCategory.Cabin, "Hytt 7312", daysAgo: 1),
            Reported(ProblemCategory.Cabin, "  hytt 7312 ", daysAgo: 5),
        ]);

        var recurring = Assert.Single(top);
        Assert.Equal(("Hytt 7312", 3), (recurring.Location, recurring.Count));
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public void The_same_place_in_two_categories_is_two_combinations()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "Toalett däck 6", daysAgo: 1),
            Reported(ProblemCategory.Cabin, "Toalett däck 6", daysAgo: 2),
            Reported(ProblemCategory.Cleaning, "Toalett däck 6", daysAgo: 3),
            Reported(ProblemCategory.Cleaning, "Toalett däck 6", daysAgo: 4),
            Reported(ProblemCategory.Other, "Toalett däck 6", daysAgo: 5),
        ]);

        Assert.Equal(
            [ProblemCategory.Cabin, ProblemCategory.Cleaning],
            top.Select(recurring => recurring.Category));
    }

    // AK-3.1.1: open and closed problems are counted, also the ones that cannot be fixed on board. OpenCount is how
    // many of the group are open now.
    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public void Closed_problems_count_and_open_count_is_the_ones_that_are_still_open()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 1, ProblemStatus.Open),
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 5, ProblemStatus.Fixed),
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 9, ProblemStatus.CannotBeFixedOnboard),
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 12, ProblemStatus.Open),
        ]);

        var recurring = Assert.Single(top);
        Assert.Equal((4, 2), (recurring.Count, recurring.OpenCount));
    }

    [Fact]
    [Trait("Krav", "AK-3.1.1")]
    public void The_last_report_is_the_newest_creation_time_and_the_problem_ids_follow_it_newest_first()
    {
        var oldest = Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 20);
        var newest = Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 1);
        var middle = Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 7);

        var recurring = Assert.Single(RecurringProblemRanking.TopFive([oldest, newest, middle]));

        Assert.Equal(newest.CreatedAt, recurring.LastReportedAt);
        Assert.Equal([newest.Id, middle.Id, oldest.Id], recurring.ProblemIds);
    }

    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void The_combinations_with_most_problems_come_first()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            .. Group(ProblemCategory.Cabin, "Hytt 402", count: 2),
            .. Group(ProblemCategory.Cleaning, "Toalett däck 6", count: 4),
            .. Group(ProblemCategory.Other, "Bildäck", count: 3),
        ]);

        Assert.Equal([4, 3, 2], top.Select(recurring => recurring.Count));
    }

    // AK-3.1.2: with the same count the combination that was reported last comes first.
    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void With_the_same_count_the_combination_reported_last_comes_first()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 6),
            Reported(ProblemCategory.Cabin, "Hytt 402", daysAgo: 7),
            Reported(ProblemCategory.Cleaning, "Toalett däck 6", daysAgo: 2),
            Reported(ProblemCategory.Cleaning, "Toalett däck 6", daysAgo: 20),
            Reported(ProblemCategory.Other, "Bildäck", daysAgo: 4),
            Reported(ProblemCategory.Other, "Bildäck", daysAgo: 5),
        ]);

        Assert.Equal(["Toalett däck 6", "Bildäck", "Hytt 402"], top.Select(recurring => recurring.Location));
    }

    // AK-3.1.2: seven combinations, and only the five most common are shown.
    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void Only_the_five_most_common_of_seven_combinations_are_shown()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            .. Group(ProblemCategory.Cabin, "Hytt 1", count: 7),
            .. Group(ProblemCategory.Cabin, "Hytt 2", count: 6),
            .. Group(ProblemCategory.Cabin, "Hytt 3", count: 5),
            .. Group(ProblemCategory.Cabin, "Hytt 4", count: 4),
            .. Group(ProblemCategory.Cabin, "Hytt 5", count: 3),
            .. Group(ProblemCategory.Cabin, "Hytt 6", count: 2),
            .. Group(ProblemCategory.Cabin, "Hytt 7", count: 2),
        ]);

        Assert.Equal(["Hytt 1", "Hytt 2", "Hytt 3", "Hytt 4", "Hytt 5"], top.Select(recurring => recurring.Location));
    }

    // The tie decides which of the two last combinations is left out.
    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void The_tie_for_the_fifth_place_goes_to_the_combination_reported_last()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            .. Group(ProblemCategory.Cabin, "Hytt 1", count: 6),
            .. Group(ProblemCategory.Cabin, "Hytt 2", count: 5),
            .. Group(ProblemCategory.Cabin, "Hytt 3", count: 4),
            .. Group(ProblemCategory.Cabin, "Hytt 4", count: 3),
            Reported(ProblemCategory.Other, "Äldre", daysAgo: 8),
            Reported(ProblemCategory.Other, "Äldre", daysAgo: 9),
            Reported(ProblemCategory.Cleaning, "Nyare", daysAgo: 1),
            Reported(ProblemCategory.Cleaning, "Nyare", daysAgo: 10),
        ]);

        Assert.Equal(["Hytt 1", "Hytt 2", "Hytt 3", "Hytt 4", "Nyare"], top.Select(recurring => recurring.Location));
    }

    // AK-3.1.2: fewer than five combinations show only the ones that exist.
    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void Fewer_than_five_combinations_show_only_those_that_recurred()
    {
        var top = RecurringProblemRanking.TopFive(
        [
            .. Group(ProblemCategory.Cabin, "Hytt 5120", count: 3),
            .. Group(ProblemCategory.RestaurantAndShop, "Butik däck 7", count: 2),
            Reported(ProblemCategory.RestaurantAndShop, "Bar däck 8", daysAgo: 9),
        ]);

        Assert.Equal(["Hytt 5120", "Butik däck 7"], top.Select(recurring => recurring.Location));
    }

    // The same count and the same newest time: the combination itself decides, so that the answer is the same
    // whatever order the database returns the problems in.
    [Fact]
    [Trait("Krav", "AK-3.1.2")]
    public void Equal_count_and_time_are_ordered_by_category_and_place_whatever_the_order_of_the_input()
    {
        ProblemOccurrence[] problems =
        [
            .. Group(ProblemCategory.Other, "Bildäck", count: 2),
            .. Group(ProblemCategory.Cabin, "Hytt 402", count: 2),
            .. Group(ProblemCategory.Cabin, "Hytt 12", count: 2),
            .. Group(ProblemCategory.Cleaning, "A", count: 2),
        ];

        var forwards = RecurringProblemRanking.TopFive(problems).Select(recurring => recurring.Location);
        var backwards = RecurringProblemRanking.TopFive(problems.Reverse()).Select(recurring => recurring.Location);

        Assert.Equal(["Hytt 12", "Hytt 402", "A", "Bildäck"], forwards);
        Assert.Equal(forwards, backwards);
    }

    private static ProblemOccurrence[] Group(ProblemCategory category, string location, int count) =>
        [.. Enumerable.Range(1, count).Select(daysAgo => Reported(category, location, daysAgo))];

    private static ProblemOccurrence Reported(
        ProblemCategory category, string location, int daysAgo, ProblemStatus status = ProblemStatus.Open) =>
        new(Guid.NewGuid(), category, location, status, Now.AddDays(-daysAgo));
}
