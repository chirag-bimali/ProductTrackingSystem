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
            var draft = await drafts.CreateCollectorDraftAsync(
                ownerId,
                new SaveKycDraftCommand(),
                ct
            );
            if (!draft.TryGetValue(out var saved, out var error))
                return error;
            caseId = saved.CaseId;
        }
        // Serialize slot updates and keep the application editable until the new reference commits.
        var editable = await LockEditableApplicationAsync(ownerId, caseId.Value, ct);
        if (!editable.TryGetValue(out var personal, out var editError))
            return editError;

        var document = await db.KycDocuments.SingleOrDefaultAsync(
            d => d.PersonalKycApplicationId == personal.Id && d.DocumentType == command.Slot,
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
            document = new KycDocument(personal.Id, command.Slot, reference);
            db.KycDocuments.Add(document);
        }
        else
        {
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
        var editable = await LockEditableApplicationAsync(ownerId, caseId, ct);
        if (!editable.TryGetValue(out var personal, out var error))
            return error;

        var removed = await db
            .KycDocuments.Where(d =>
                d.PersonalKycApplicationId == personal.Id && d.Id == documentId
            )
            .ExecuteDeleteAsync(ct);
        if (removed == 0)
            return Error.NotFound("kyc.document_not_found", "The KYC document was not found.");

        await transaction.CommitAsync(ct);
        return Unit.Value;
    }

    private async Task<Result<PersonalKycApplication>> LockEditableApplicationAsync(
        Guid ownerId,
        Guid caseId,
        CancellationToken ct
    )
    {
        var personal = await db
            .PersonalKycApplications.FromSql(
                $"""
                SELECT p.* FROM "PersonalKycApplications" p
                JOIN "KycCases" c ON c."PersonalKycApplicationId" = p."Id"
                WHERE c."Id" = {caseId} AND p."UserId" = {ownerId}
                  AND c."BusinessKycApplicationId" IS NULL
                FOR UPDATE OF p
                """
            )
            .SingleOrDefaultAsync(ct);
        if (personal is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");
        if (personal.Status != KycApplicationStatus.Draft)
            return Error.Conflict("kyc.not_editable", "The personal application is not editable.");
        return personal;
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
