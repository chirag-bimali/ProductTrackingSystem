using Microsoft.EntityFrameworkCore;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.ApproveKyc;
using PTS.Application.Features.Kyc.Commands.RejectKyc;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycReviewWriter(AppDbContext db) : IKycReviewWriter
{
    public Task<Result<Unit>> ApproveAsync(
        Guid reviewerId,
        ApproveKycCommand command,
        CancellationToken ct
    ) =>
        DecideAsync(
            reviewerId,
            command.ApplicationId,
            command.ExpectedVersion,
            command.Business,
            KycReviewDecision.Approved,
            null,
            ct
        );

    public Task<Result<Unit>> RejectAsync(
        Guid reviewerId,
        RejectKycCommand command,
        CancellationToken ct
    ) =>
        DecideAsync(
            reviewerId,
            command.ApplicationId,
            command.ExpectedVersion,
            command.Business,
            KycReviewDecision.Rejected,
            command.Reason.Trim(),
            ct
        );

    private async Task<Result<Unit>> DecideAsync(
        Guid reviewerId,
        Guid applicationId,
        uint expectedVersion,
        bool reviewBusiness,
        KycReviewDecision decision,
        string? reason,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Every writer locks the personal row first. Both sections use its xmin as the case version.
        var personal = await db
            .PersonalKycApplications.FromSql(
                $"""
                SELECT p.*, p.xmin FROM "PersonalKycApplications" p
                JOIN "KycCases" c ON c."PersonalKycApplicationId" = p."Id"
                JOIN "LocalAdmins" a ON a."MunicipalityId" = c."ReviewMunicipalityId"
                WHERE (({reviewBusiness} AND c."BusinessKycApplicationId" = {applicationId})
                  OR (NOT {reviewBusiness} AND p."Id" = {applicationId}))
                  AND c."BusinessKycApplicationId" IS NOT NULL AND a."UserId" = {reviewerId}
                FOR UPDATE OF p FOR SHARE OF a
                """
            )
            .SingleOrDefaultAsync(ct);

        if (personal == null)
            return Error.NotFound("kyc.review_not_found", "The applicant review was not found.");
        var c = await db
            .KycCases.Include(c => c.Business)
            .SingleAsync(c => c.PersonalKycApplicationId == personal.Id, ct);
        var assigned = await db.LocalAdmins.AnyAsync(
            a => a.UserId == reviewerId && a.MunicipalityId == c.ReviewMunicipalityId,
            ct
        );
        if (!assigned || personal.Version != expectedVersion)
            return Changed;
        var b = c.Business!;
        var now = DateTime.UtcNow;
        if (reviewBusiness)
        {
            if (
                personal.Status != KycApplicationStatus.Approved
                || b.Status != KycApplicationStatus.PendingReview
            )
                return Changed;
            b.Decide(decision);
            if (decision == KycReviewDecision.Approved)
            {
                Guid? factoryId = null;
                if (b.Kind == BusinessKind.Factory)
                {
                    var factory = await db.Factories.SingleOrDefaultAsync(
                        f => f.PanNumber == b.PanNumber,
                        ct
                    );
                    if (factory != null && factory.FactoryAdminId != personal.UserId)
                        return Error.Conflict(
                            "kyc.factory_owner",
                            "The registered factory has a different owner."
                        );
                    factoryId = factory?.Id;
                }
                db.ApprovedBusinesses.Add(new ApprovedBusiness(personal.UserId, b.Id, factoryId));
            }
            personal.Touch(now);
        }
        else if (
            personal.Status == KycApplicationStatus.PendingReview
            && b.Status == KycApplicationStatus.WaitingForPersonalApproval
        )
        {
            if (decision == KycReviewDecision.Approved)
            {
                personal.Approve(now);
                b.Release(now);
            }
            else
                personal.Reject(now);
        }
        else if (
            personal.Status == KycApplicationStatus.Approved
            && b.Status == KycApplicationStatus.PendingReview
            && b.TransferredForReview
            && decision == KycReviewDecision.Rejected
        )
        {
            b.ReturnToPersonalReview();
            personal.Reject(now, reassessTransferredApproval: true);
        }
        else
            return Changed;

        db.KycReviewHistory.Add(
            new KycReviewHistory(
                personal.Id,
                reviewerId,
                c.ReviewMunicipalityId!.Value,
                decision,
                reason,
                reviewBusiness ? b.Id : null
            )
        );
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Unit.Value;
    }

    private static Error Changed =>
        Error.Conflict("kyc.review_changed", "The application has changed. Reload the review.");
}
