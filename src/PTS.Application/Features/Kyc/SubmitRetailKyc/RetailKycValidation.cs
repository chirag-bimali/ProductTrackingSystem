using System.Text.RegularExpressions;
using NepDate;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.SubmitRetailKyc;

internal static partial class RetailKycValidation
{
    private static readonly TimeSpan NepalUtcOffset = TimeSpan.FromMinutes(345);

    public static Error Invalid(string field, string message) =>
        Error.Validation(
            "Validation.Failed",
            "One or more KYC fields are invalid.",
            new Dictionary<string, string[]> { [field] = [message] }
        );

    public static Error? ValidateDates(
        RetailKycFields fields,
        out DateOnly birth,
        out DateOnly issue
    )
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(NepalUtcOffset).DateTime);
        var birthError = ValidateDate(
            fields.BirthDateBs,
            nameof(fields.BirthDateBs),
            today,
            out birth
        );
        var issueError = ValidateDate(
            fields.CitizenshipIssueDateBs,
            nameof(fields.CitizenshipIssueDateBs),
            today,
            out issue
        );
        if (birthError is not null || issueError is not null)
            return birthError ?? issueError;

        return issue < birth
            ? Invalid(
                nameof(fields.CitizenshipIssueDateBs),
                "The citizenship issue date cannot be before the birth date."
            )
            : null;
    }

    private static Error? ValidateDate(string value, string field, DateOnly today, out DateOnly ad)
    {
        ad = default;
        if (
            value is not { Length: 10 }
            || !BsDateFormat().IsMatch(value)
            || !NepaliDate.TryParse(value, out var bs)
        )
            return Invalid(
                field,
                "Enter a valid Bikram Sambat date in yyyy-MM-dd format (1901–2199 BS)."
            );

        ad = DateOnly.FromDateTime(bs.EnglishDate);
        return ad <= today ? null : Invalid(field, "The date cannot be in the future.");
    }

    [GeneratedRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex BsDateFormat();
}
