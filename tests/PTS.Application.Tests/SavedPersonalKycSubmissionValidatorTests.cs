using PTS.Application.Features.Kyc.Commands.SubmitKyc;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Kyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class SavedPersonalKycSubmissionValidatorTests
{
    private readonly SavedPersonalKycSubmissionValidator validator = new();
    private static readonly Ward HomeWard = new(id: 50, municipalityId: 3, number: 10);
    private static readonly KycDocumentType[] AllSlots =
        [KycDocumentType.CitizenshipFront, KycDocumentType.CitizenshipBack, KycDocumentType.PersonalPhoto];

    private static PersonalKycApplication Draft(DateOnly? birthDate) =>
        new(Guid.NewGuid(), "Hari", birthDate, "00123", 3, 50);

    [Fact]
    public void Complete_draft_needs_no_street_and_keeps_leading_zeroes()
    {
        var draft = Draft(new DateOnly(1998, 2, 1));
        var result = validator.Validate(new SavedPersonalKycSubmission(draft, HomeWard, AllSlots));

        Assert.True(result.IsValid);
        Assert.Equal("00123", draft.CitizenshipNumber);
    }

    [Fact]
    public void Reports_missing_birth_date_and_back_image_together()
    {
        var submission = new SavedPersonalKycSubmission(
            Draft(null), HomeWard, [KycDocumentType.CitizenshipFront, KycDocumentType.PersonalPhoto]);

        var errors = validator.Validate(submission).ToDictionary();

        Assert.Equal(2, errors.Count);
        Assert.Equal("Enter your date of birth.", Assert.Single(errors["DateOfBirth"]));
        Assert.Equal("Upload the back of your citizenship card.", Assert.Single(errors["CitizenshipBack"]));
    }

    [Theory]
    [InlineData(50, 4)]
    [InlineData(51, 3)]
    [InlineData(null, 3)]
    public void Ward_must_exist_and_match_both_saved_ids(int? wardId, int municipalityId)
    {
        var ward = wardId.HasValue ? new Ward(wardId.Value, municipalityId, 10) : null;
        var submission = new SavedPersonalKycSubmission(Draft(new DateOnly(1998, 2, 1)), ward, AllSlots);

        var failure = Assert.Single(validator.Validate(submission).Errors);

        Assert.Equal("ResidentialWardId", failure.PropertyName);
        Assert.Equal("Select a ward in your home municipality.", failure.ErrorMessage);
    }

    [Fact]
    public void Empty_draft_reports_each_required_field_and_slot()
    {
        var draft = new PersonalKycApplication(Guid.NewGuid(), legalName: " ", citizenshipNumber: " ");
        var submission = new SavedPersonalKycSubmission(draft, null, []);

        var errors = validator.Validate(submission).ToDictionary();

        Assert.Equal(new[] { "CitizenshipBack", "CitizenshipFront", "CitizenshipNumber",
            "DateOfBirth", "LegalName", "PersonalPhoto", "ResidentialMunicipalityId", "ResidentialWardId" },
            errors.Keys.Order());
        Assert.Equal("Select your home ward.", Assert.Single(errors["ResidentialWardId"]));
    }
}
