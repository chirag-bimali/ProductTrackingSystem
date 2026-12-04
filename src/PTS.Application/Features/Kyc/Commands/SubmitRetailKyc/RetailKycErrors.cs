using PTS.Application.Common.Response;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

// Every error this feature can return. The codes are part of the API contract.
internal static class RetailKycErrors
{
    private const string ValidationCode = "Validation.Failed";
    private const string ValidationDescription = "One or more KYC fields are invalid.";

    public static Error Invalid(string field, string message) =>
        Error.Validation(
            ValidationCode,
            ValidationDescription,
            new Dictionary<string, string[]> { [field] = [message] }
        );

    public static Error Unauthenticated() =>
        Error.Unauthorized("auth.unauthenticated", "You must be logged in to file KYC.");

    public static Error BusinessProfileNotFound() =>
        Error.NotFound("kyc.business_profile_not_found", "The Business Profile was not found.");

    public static Error BusinessProfileAlreadyFiled() =>
        Error.Conflict(
            "kyc.business_profile_already_filed",
            "The Business Profile already has an initial KYC Submission."
        );

    public static Error RequestIdConflict() =>
        Error.Conflict(
            "kyc.request_id_conflict",
            "This request identifier was already used for a different filing."
        );
}
