using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Abstractions.Storage;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Commands.UploadKycDocument;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Repositories;

public sealed class KycDocumentWriter(
    AppDbContext db,
    IPrivateFileStore files,
    IKycDraftRepository drafts,
    ILogger<KycDocumentWriter> logger
) : IKycDocumentWriter
{
    public async Task<Result<UploadedKycDocument>> SaveAsync(
        Guid ownerId,
        UploadKycDocumentCommand command,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var caseId = command.CaseId;
        if (caseId is null)
        {
            var draft = await drafts.CreateOwnerDraftAsync(ownerId, new SaveKycDraftCommand(), ct);
            if (!draft.TryGetValue(out var saved, out var error))
                return error;
            caseId = saved.CaseId;
        }
        // Serialize slot updates and keep the application editable until the new reference commits.
        var editable = await db.LockOwnedApplicationAsync(ownerId, caseId.Value, ct);
        if (!editable.TryGetValue(out var personal, out var editError))
            return editError;

        var business = await db
            .KycCases.Where(c => c.Id == caseId)
            .Select(c => c.Business!)
            .SingleAsync(ct);
        if (!BusinessKycRequirements.Allows(business.Kind, command.Slot))
            return Error.Validation(
                "kyc.invalid_slot",
                "This document does not belong to the owner's business type."
            );
        var status =
            command.Slot <= KycDocumentType.PersonalPhoto ? personal.Status : business.Status;
        if (status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected))
            return KycApplicationLock.NotEditable;

        var isLand = command.Slot is KycDocumentType.LandLease or KycDocumentType.LandOwnership;
        var document = await db.KycDocuments.SingleOrDefaultAsync(
            d =>
                d.PersonalKycApplicationId == personal.Id
                && (
                    d.DocumentType == command.Slot
                    || isLand
                        && (
                            d.DocumentType == KycDocumentType.LandOwnership
                            || d.DocumentType == KycDocumentType.LandLease
                        )
                ),
            ct
        );
        // The first-upload route fills an empty slot. A late retry must not replace it.
        if (command.CaseId is null && document is not null)
            return Describe(caseId.Value, document);

        string reference;
        try
        {
            using var content = new MemoryStream(command.Content, writable: false);
            reference = await files.WriteAsync(FileArea.Kyc, content, ct);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return Error.Failure("kyc.storage_failed", "The document could not be stored.");
        }

        if (document is null)
        {
            var businessId =
                command.Slot > KycDocumentType.PersonalPhoto ? (Guid?)business.Id : null;
            document = new KycDocument(personal.Id, command.Slot, reference, businessId);
            db.KycDocuments.Add(document);
        }
        else
        {
            if (isLand)
                document.ChangeLandProof(command.Slot);
            document.ReplaceFile(reference);
        }

        try
        {
            await db.SaveChangesAsync(ct);
            // Return PostgreSQL's timestamp precision on first delivery and retry.
            await db.Entry(document).ReloadAsync(ct);
        }
        catch
        {
            try
            {
                files.Discard(reference);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(
                    ex,
                    "Could not discard unpublished KYC file {FileReference}.",
                    reference
                );
            }
            throw;
        }

        // A lost commit acknowledgement does not prove rollback. Do not discard the file here.
        await transaction.CommitAsync(ct);
        return Describe(caseId.Value, document);
    }

    public async Task<Result<Unit>> RemoveAsync(
        Guid ownerId,
        Guid caseId,
        Guid documentId,
        CancellationToken ct
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var editable = await db.LockOwnedApplicationAsync(ownerId, caseId, ct);
        if (!editable.TryGetValue(out var personal, out var error))
            return error;

        var document = await db.KycDocuments.SingleOrDefaultAsync(
            d => d.PersonalKycApplicationId == personal.Id && d.Id == documentId,
            ct
        );
        if (document == null)
            return Error.NotFound("kyc.document_not_found", "The KYC document was not found.");
        var status =
            document.DocumentType <= KycDocumentType.PersonalPhoto
                ? personal.Status
                : await db
                    .KycCases.Where(c => c.Id == caseId)
                    .Select(c => c.Business!.Status)
                    .SingleAsync(ct);
        if (status is not (KycApplicationStatus.Draft or KycApplicationStatus.Rejected))
            return KycApplicationLock.NotEditable;
        db.KycDocuments.Remove(document);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return Unit.Value;
    }

    private static UploadedKycDocument Describe(Guid caseId, KycDocument document) =>
        new(
            caseId,
            document.PersonalKycApplicationId,
            new KycDocumentMetadata(
                document.Id,
                document.DocumentType.ToString(),
                document.UploadedAt
            )
        );
}
