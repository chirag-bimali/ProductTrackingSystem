using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using Xunit;

namespace PTS.Application.Tests;

public sealed class SaveKycDraftCommandValidatorTests
{
    private readonly SaveKycDraftCommandValidator validator = new();

    [Fact]
    public void Allows_an_empty_first_save_and_partial_edits()
    {
        Assert.True(validator.Validate(new SaveKycDraftCommand()).IsValid);

        var edit = new SaveKycDraftCommand(CitizenshipNumber: "00123", ResidentialWardId: 50)
        {
            CaseId = Guid.NewGuid()
        };
        Assert.True(validator.Validate(edit).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_blank_text_only_for_supplied_fields(string blank)
    {
        var command = new SaveKycDraftCommand(
            LegalName: blank, CitizenshipNumber: blank, ResidentialAddressLine: blank);

        var errors = validator.Validate(command).ToDictionary();

        Assert.Equal(new[] { "CitizenshipNumber", "LegalName", "ResidentialAddressLine" }, errors.Keys.Order());
    }

    [Fact]
    public void Accepts_supplied_text_and_a_birth_date_of_today()
    {
        var command = new SaveKycDraftCommand(
            LegalName: "Hari Sharma",
            DateOfBirth: DateOnly.FromDateTime(DateTime.Today),
            CitizenshipNumber: "001-23",
            ResidentialAddressLine: "Ward 10, Baneshwor");

        Assert.True(validator.Validate(command).IsValid);
    }

    [Fact]
    public void Rejects_a_future_birth_date_on_a_partial_draft()
    {
        var command = new SaveKycDraftCommand(DateOfBirth: DateOnly.MaxValue);

        Assert.Equal(nameof(command.DateOfBirth), Assert.Single(validator.Validate(command).Errors).PropertyName);
    }

    [Theory]
    [InlineData(0, -1)]
    [InlineData(-1, 0)]
    public void Reports_each_invalid_id_supplied(int municipalityId, int wardId)
    {
        var edit = new SaveKycDraftCommand(
            ResidentialMunicipalityId: municipalityId,
            ResidentialWardId: wardId
        ) { CaseId = Guid.Empty };

        var errors = validator.Validate(edit).ToDictionary();

        Assert.Equal(new[] { "CaseId", "ResidentialMunicipalityId", "ResidentialWardId" }, errors.Keys.Order());
    }
}
