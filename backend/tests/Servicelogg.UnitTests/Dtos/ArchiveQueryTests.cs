using System.ComponentModel.DataAnnotations;
using Servicelogg.Api.Domain;
using Servicelogg.Api.Dtos;

namespace Servicelogg.UnitTests.Dtos;

public class ArchiveQueryTests
{
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void An_empty_query_is_valid_and_asks_for_the_first_page_of_twenty()
    {
        var query = new ArchiveQuery();

        Assert.Empty(Errors(query));
        Assert.Equal((1, 20), (query.Page, query.PageSize));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void Every_filter_at_once_is_valid()
    {
        var query = new ArchiveQuery
        {
            Q = "hytt",
            Category = ProblemCategory.Cabin,
            Status = ProblemStatus.Fixed,
            ShipId = 1,
            From = new DateOnly(2026, 1, 1),
            To = new DateOnly(2026, 12, 1),
            Page = 3,
            PageSize = 50,
        };

        Assert.Empty(Errors(query));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(51)]
    [InlineData(1000)]
    [Trait("Krav", "AK-3.2.1")]
    public void A_page_size_outside_one_to_fifty_is_invalid(int pageSize)
    {
        Assert.Contains(nameof(ArchiveQuery.PageSize), Errors(new ArchiveQuery { PageSize = pageSize }));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(50)]
    [Trait("Krav", "AK-3.2.1")]
    public void The_limits_of_the_page_size_are_valid(int pageSize)
    {
        Assert.Empty(Errors(new ArchiveQuery { PageSize = pageSize }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [Trait("Krav", "AK-3.2.1")]
    public void A_page_before_the_first_is_invalid(int page)
    {
        Assert.Contains(nameof(ArchiveQuery.Page), Errors(new ArchiveQuery { Page = page }));
    }

    // The skip count is (page - 1) * page size, which must not overflow.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_page_so_high_that_the_skip_count_would_overflow_is_invalid()
    {
        Assert.Empty(Errors(new ArchiveQuery { Page = 1_000_000, PageSize = 50 }));
        Assert.Contains(nameof(ArchiveQuery.Page), Errors(new ArchiveQuery { Page = 1_000_001 }));
        Assert.Contains(nameof(ArchiveQuery.Page), Errors(new ArchiveQuery { Page = int.MaxValue }));
    }

    // Only the closed problems are in the archive, so Open is no status to filter on.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void Open_is_not_a_status_in_the_archive()
    {
        Assert.Contains(nameof(ArchiveQuery.Status), Errors(new ArchiveQuery { Status = ProblemStatus.Open }));
    }

    [Theory]
    [InlineData(ProblemStatus.Fixed)]
    [InlineData(ProblemStatus.CannotBeFixedOnboard)]
    [Trait("Krav", "AK-3.2.1")]
    public void Both_closed_statuses_are_valid(ProblemStatus status)
    {
        Assert.Empty(Errors(new ArchiveQuery { Status = status }));
    }

    // A problem belongs to a ship or to a terminal, so both at once can never match.
    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_ship_and_a_terminal_at_once_is_invalid()
    {
        Assert.Contains(nameof(ArchiveQuery.TerminalId), Errors(new ArchiveQuery { ShipId = 1, TerminalId = 1 }));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("Krav", "AK-3.2.1")]
    public void A_unit_id_below_one_is_invalid(int id)
    {
        Assert.Contains(nameof(ArchiveQuery.ShipId), Errors(new ArchiveQuery { ShipId = id }));
        Assert.Contains(nameof(ArchiveQuery.TerminalId), Errors(new ArchiveQuery { TerminalId = id }));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_period_that_ends_before_it_starts_is_invalid()
    {
        var query = new ArchiveQuery { From = new DateOnly(2026, 12, 2), To = new DateOnly(2026, 12, 1) };

        Assert.Contains(nameof(ArchiveQuery.To), Errors(query));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_period_of_one_day_is_valid()
    {
        var day = new DateOnly(2026, 12, 1);

        Assert.Empty(Errors(new ArchiveQuery { From = day, To = day }));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_search_text_of_more_than_100_characters_is_invalid()
    {
        Assert.Empty(Errors(new ArchiveQuery { Q = new string('a', 100) }));
        Assert.Contains(nameof(ArchiveQuery.Q), Errors(new ArchiveQuery { Q = new string('a', 101) }));
    }

    // Postgres refuses the NUL character in text (22021), which would be a 500, and the other control characters
    // cannot be typed in the search field either.
    [Theory]
    [InlineData("\0")]
    [InlineData("hytt\0")]
    [InlineData("\u001f")]
    [InlineData("rad1\nrad2")]
    [Trait("Krav", "AK-3.2.1")]
    public void A_search_text_with_a_control_character_is_invalid(string text)
    {
        Assert.Contains(nameof(ArchiveQuery.Q), Errors(new ArchiveQuery { Q = text }));
    }

    [Fact]
    [Trait("Krav", "AK-3.2.1")]
    public void A_search_text_with_letters_digits_spaces_and_punctuation_is_valid()
    {
        Assert.Empty(Errors(new ArchiveQuery { Q = "Hytt 3105, åäö: 100% (C:\\temp)" }));
    }

    private static List<string> Errors(ArchiveQuery query)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(query, new ValidationContext(query), results, validateAllProperties: true);
        return [.. results.SelectMany(result => result.MemberNames)];
    }
}
