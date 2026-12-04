using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Domain.Entities;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal sealed record RetailKycLocations(Ward PersonalWard, Ward BusinessWard);

internal static class RetailKycLocationResolution
{
    public static async Task<Result<RetailKycLocations>> ResolveAsync(
        ILocationRepository locations,
        RetailKycFields fields,
        CancellationToken ct
    )
    {
        if (!await locations.DistrictExistsAsync(fields.CitizenshipIssuingDistrictId, ct))
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.CitizenshipIssuingDistrictId,
                "Select an existing citizenship issuing district."
            );

        var personalWard = await locations.GetWardWithParentsAsync(
            fields.PersonalAddressWardId,
            ct
        );
        if (personalWard is null)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.PersonalAddressWardId,
                "Select an existing personal address ward."
            );

        var businessWard = await locations.GetWardWithParentsAsync(
            fields.BusinessPrimaryWardId,
            ct
        );
        if (businessWard is null)
            return RetailKycErrors.Invalid(
                RetailKycFieldNames.BusinessPrimaryWardId,
                "Select an existing primary business ward."
            );

        return new RetailKycLocations(personalWard, businessWard);
    }
}
