using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Dates;
using Xunit;

namespace PTS.Application.Tests;

public sealed class DateTests
{
    [Fact]
    public void Parses_a_valid_bikram_sambat_date()
    {
        var result = BikramSambatDate.Parse("2057-01-01", "birthDateBs");

        Assert.True(result.TryGetValue(out var date, out var error), error?.Description);
        Assert.Equal("2057-01-01", date.Bs);
        Assert.Equal(new DateOnly(2000, 4, 13), date.Ad);
    }

    [Theory]
    [InlineData("2081-13-01")]
    [InlineData("2081-01-32")]
    [InlineData("1900-12-01")]
    [InlineData("2081-1-01")]
    [InlineData("")]
    public void Rejects_invalid_dates(string value)
    {
        var result = BikramSambatDate.Parse(value, "birthDateBs");

        Assert.False(result.TryGetValue(out _, out var error));
        Assert.Contains(
            "valid Bikram Sambat date",
            TestData.AssertValidationField(error, "birthDateBs")[0]
        );
    }

    [Fact]
    public void Rejects_future_dates()
    {
        var result = BikramSambatDate.Parse("2100-01-01", "birthDateBs");

        Assert.False(result.TryGetValue(out _, out var error));
        Assert.Equal(
            "The date cannot be in the future.",
            TestData.AssertValidationField(error, "birthDateBs")[0]
        );
    }

    [Fact]
    public void Issue_date_cannot_precede_birth_date()
    {
        var result = RetailKycDates.Validate(
            TestData.Fields(birth: "2081-01-01", issue: "2057-01-01")
        );

        Assert.False(result.TryGetValue(out _, out var error));
        TestData.AssertValidationField(error, "citizenshipIssueDateBs");
    }

    [Fact]
    public void Valid_dates_are_returned_as_a_pair()
    {
        var result = RetailKycDates.Validate(
            TestData.Fields(birth: "2057-01-01", issue: "2081-01-01")
        );

        Assert.True(result.TryGetValue(out var dates, out var error), error?.Description);
        Assert.Equal(new DateOnly(2000, 4, 13), dates.BirthDate.Ad);
        Assert.Equal(new DateOnly(2024, 4, 13), dates.CitizenshipIssueDate.Ad);
    }
}
