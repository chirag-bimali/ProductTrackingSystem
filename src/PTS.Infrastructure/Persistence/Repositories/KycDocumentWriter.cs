using Microsoft.EntityFrameworkCore;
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
    IKycDraftRepository drafts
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
        var personal = await db
            .PersonalKycApplications.FromSql(
                $"""
                SELECT p.* FROM "PersonalKycApplications" p
                JOIN "KycCases" c ON c."PersonalKycApplicationId" = p."Id"
                WHERE c."Id" = {caseId.Value} AND p."UserId" = {ownerId}
                  AND c."BusinessKycApplicationId" IS NULL
                FOR UPDATE OF p
                """
            )
            .SingleOrDefaultAsync(ct);
        if (personal is null)
            return Error.NotFound("kyc.case_not_found", "The KYC case was not found.");
        if (personal.Status != KycApplicationStatus.Draft)
            return Error.Conflict("kyc.not_editable", "The personal application is not editable.");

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

        await db.SaveChangesAsync(ct);
        // Return the persisted timestamp (PostgreSQL stores microseconds) on first delivery and retry.
        await db.Entry(document).ReloadAsync(ct);
        await transaction.CommitAsync(ct);
        return Describe(caseId.Value, document);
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
