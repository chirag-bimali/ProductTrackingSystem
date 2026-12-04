using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Dates;

internal sealed record RetailKycDates(
    BikramSambatDate BirthDate,
    BikramSambatDate CitizenshipIssueDate
)
{
    public static Result<RetailKycDates> Validate(RetailKycFields fields)
    {
        var birth = BikramSambatDate.Parse(
            fields.BirthDateBs,
            RetailKycFieldNames.BirthDateBs
        );
        var issue = BikramSambatDate.Parse(
            fields.CitizenshipIssueDateBs,
            RetailKycFieldNames.CitizenshipIssueDateBs
        );

        if (!birth.TryGetValue(out var birthDate, out var birthError))
            return birthError;

        if (!issue.TryGetValue(out var issueDate, out var issueError))
            return issueError;

        return issueDate.Ad < birthDate.Ad
            ? RetailKycErrors.Invalid(
                RetailKycFieldNames.CitizenshipIssueDateBs,
                "The citizenship issue date cannot be before the birth date."
            )
            : new RetailKycDates(birthDate, issueDate);
    }
}
