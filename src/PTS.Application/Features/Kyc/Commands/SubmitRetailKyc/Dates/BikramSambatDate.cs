using System.Text.RegularExpressions;
using NepDate;
using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Dates;

internal readonly partial record struct BikramSambatDate(string Bs, DateOnly Ad)
{
    private static readonly TimeSpan NepalUtcOffset = TimeSpan.FromMinutes(345);

    public static Result<BikramSambatDate> Parse(string text, string field)
    {
        if (
            text is not { Length: 10 }
            || !BsDateFormat().IsMatch(text)
            || !NepaliDate.TryParse(text, out var bs)
        )
        {
            return RetailKycErrors.Invalid(
                field,
                "Enter a valid Bikram Sambat date in yyyy-MM-dd format (1901–2199 BS)."
            );
        }

        var ad = DateOnly.FromDateTime(bs.EnglishDate);
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(NepalUtcOffset).DateTime);

        return ad <= today
            ? new BikramSambatDate(text, ad)
            : RetailKycErrors.Invalid(field, "The date cannot be in the future.");
    }

    [GeneratedRegex("^[0-9]{4}-[0-9]{2}-[0-9]{2}$", RegexOptions.CultureInvariant)]
    private static partial Regex BsDateFormat();
}
