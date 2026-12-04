using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using Xunit;

namespace PTS.Application.Tests;

public sealed class KycEvidenceBudgetTests
{
    [Fact]
    public void Per_file_limit_is_five_mebibytes()
    {
        var budget = new KycEvidenceBudget();

        Assert.Null(budget.Charge(Upload("shopRegistration", RetailKycUploadLimits.MaximumFileBytes)));
        var error = budget.Charge(
            Upload("shopRegistration", RetailKycUploadLimits.MaximumFileBytes + 1)
        );

        TestData.AssertValidationField(error, "shopRegistration");
    }

    [Fact]
    public void Combined_limit_is_twenty_five_mebibytes()
    {
        var budget = new KycEvidenceBudget();
        for (var index = 0; index < 5; index++)
            Assert.Null(
                budget.Charge(
                    Upload($"field{index}", RetailKycUploadLimits.MaximumFileBytes)
                )
            );

        var error = budget.Charge(Upload("extra", 1));

        TestData.AssertValidationField(error, "evidence");
    }

    private static KycUpload Upload(string field, long length) =>
        new(
            field,
            "file.pdf",
            length,
            () => throw new InvalidOperationException("The budget must not open the stream.")
        );
}
