using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Security;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Dates;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;
using PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;

public sealed class SubmitRetailKycCommandHandler(
    ICurrentUser user,
    IUserRepository users,
    ILocationRepository locations,
    IKycSubmissionRepository submissions
) : ICommandHandler<SubmitRetailKycCommand, KycSubmissionReceipt>
{
    public async Task<Result<KycSubmissionReceipt>> Handle(
        SubmitRetailKycCommand request,
        CancellationToken ct
    )
    {
        if (user.Id is not { } applicantId || await users.GetByIdAsync(applicantId, ct) is null)
            return RetailKycErrors.Unauthenticated();

        var fields = request.Fields.Normalize();

        if (!RetailKycDates.Validate(fields).TryGetValue(out var dates, out var dateError))
            return dateError;

        if (
            !(await RetailKycEvidenceValidation.ValidateAsync(request.Uploads, ct)).TryGetValue(
                out var evidence,
                out var evidenceError
            )
        )
            return evidenceError;

        var fingerprint = RetailKycFingerprint.Compute(fields, evidence);

        // Same requestId from the same applicant replays the stored receipt.
        if (
            await submissions.FindByRequestIdAsync(applicantId, fields.RequestId, ct) is
            { } replayed
        )
            return RetailKycReplay.Resolve(replayed, fingerprint);

        if (
            !(
                await RetailKycProfileResolution.ResolveAsync(submissions, applicantId, fields, ct)
            ).TryGetValue(out var profile, out var profileError)
        )
            return profileError;

        // An already-filed profile is not a validation error; it means this filing lost a race.
        if (profile.AlreadyFiled)
            return await ResolveLostRaceAsync(applicantId, fields.RequestId, fingerprint, ct);

        if (
            !(await RetailKycLocationResolution.ResolveAsync(locations, fields, ct)).TryGetValue(
                out var wards,
                out var locationError
            )
        )
            return locationError;

        var documents = new RetailKycDocuments(evidence);
        var filing = RetailKycSubmissionFactory.Create(
            applicantId,
            fields,
            dates,
            wards,
            profile.Profile,
            documents,
            fingerprint
        );

        return await submissions.TryFileAsync(
            filing.Submission,
            filing.NewProfile,
            documents.Staged,
            ct
        )
            ? KycSubmissionReceipt.From(filing.Submission, wards.PersonalWard, wards.BusinessWard)
            : await ResolveLostRaceAsync(applicantId, fields.RequestId, fingerprint, ct);
    }

    private async Task<Result<KycSubmissionReceipt>> ResolveLostRaceAsync(
        Guid applicantId,
        Guid requestId,
        string fingerprint,
        CancellationToken ct
    ) =>
        await submissions.FindByRequestIdAsync(applicantId, requestId, ct) is { } existing
            ? RetailKycReplay.Resolve(existing, fingerprint)
            : RetailKycErrors.BusinessProfileAlreadyFiled();
}
