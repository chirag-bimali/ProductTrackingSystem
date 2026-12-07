using PTS.Application.Features.Kyc.Commands.SubmitKyc;
using Xunit;

namespace PTS.Application.Tests;

public sealed class SubmitKycCommandValidatorTests
{
    [Fact]
    public void Command_validation_checks_the_id_separately_from_the_saved_submission()
    {
        var validator = new SubmitKycCommandValidator();

        var failure = Assert.Single(validator.Validate(new SubmitKycCommand(Guid.Empty)).Errors);
        Assert.Equal(nameof(SubmitKycCommand.CaseId), failure.PropertyName);
        Assert.True(validator.Validate(new SubmitKycCommand(Guid.NewGuid())).IsValid);
    }
}
