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
    public Task<Result<Unit>> ApprovePersonalAsync(Guid reviewerId, ApproveKycCommand command, CancellationToken ct) =>
        ReviewPersonalAsync(reviewerId, command.ApplicationId, command.ExpectedVersion, KycReviewDecision.Approved, null, ct);

    public Task<Result<Unit>> RejectPersonalAsync(Guid reviewerId, RejectKycCommand command, CancellationToken ct) =>
        ReviewPersonalAsync(reviewerId, command.ApplicationId, command.ExpectedVersion, KycReviewDecision.Rejected, command.Reason.Trim(), ct);

    private async Task<Result<Unit>> ReviewPersonalAsync(Guid reviewerId, Guid applicationId,
        uint expectedVersion, KycReviewDecision outcome, string? reason, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var personal = await db.PersonalKycApplications.FromSql(
            $"""
            SELECT p.*, p.xmin FROM "PersonalKycApplications" p
            JOIN "KycCases" c ON c."PersonalKycApplicationId" = p."Id"
            JOIN "LocalAdmins" a ON a."MunicipalityId" = c."ReviewMunicipalityId"
            WHERE p."Id" = {applicationId} AND a."UserId" = {reviewerId}
              AND c."BusinessKycApplicationId" IS NULL
            FOR UPDATE OF p FOR SHARE OF c, a
            """
        ).SingleOrDefaultAsync(ct);

        if (personal is null)
            return Error.NotFound("kyc.review_not_found", "The applicant review was not found.");
        if (personal.Status != KycApplicationStatus.PendingReview || personal.Version != expectedVersion)
            return Error.Conflict("kyc.review_changed", "The application has changed. Reload the review.");

        var municipalityId = await db.LocalAdmins.Where(a => a.UserId == reviewerId)
            .Select(a => a.MunicipalityId).SingleAsync(ct);
        var decision = new KycReviewHistory(personal.Id, reviewerId, municipalityId, outcome, reason);
        if (outcome == KycReviewDecision.Approved)
            personal.Approve(decision.ReviewedAt);
        else
            personal.Reject(decision.ReviewedAt);
        db.KycReviewHistory.Add(decision);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Unit.Value;
    }
}
