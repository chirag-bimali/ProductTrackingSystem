using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.Commands.RemoveKycDocument;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;
using PTS.Application.Features.Kyc.Commands.SubmitKyc;
using PTS.Application.Features.Kyc.Commands.UploadKycDocument;
using PTS.Application.Features.Kyc.Queries.GetMyKyc;
using PTS.Application.Features.Kyc.Queries.OpenKycDocument;
using PTS.Domain.Entities.Kyc;

namespace PTS.API.Controllers;

[Authorize]
public sealed class KycController(IDispatcher dispatcher) : ApiControllerBase
{
    public sealed record DocumentUpload(KycDocumentType Slot, IFormFile File);

    [HttpPost("cases/{caseId:guid}/submit")]
    public async Task<IActionResult> Submit(Guid caseId, CancellationToken ct)
    {
        var result = await dispatcher.DispatchCommand<SubmitKycCommand, Unit>(new(caseId), ct);
        return FromNoContent(result);
    }

    [HttpDelete("cases/{caseId:guid}/documents/{documentId:guid}")]
    public async Task<IActionResult> RemoveDocument(Guid caseId, Guid documentId, CancellationToken ct)
    {
        var result = await dispatcher.DispatchCommand<RemoveKycDocumentCommand, Unit>(
            new RemoveKycDocumentCommand(caseId, documentId), ct
        );
        return FromNoContent(result);
    }

    [HttpGet("documents/{documentId:guid}")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> DownloadDocument(Guid documentId, CancellationToken ct)
    {
        var result = await dispatcher.DispatchQuery<OpenKycDocumentQuery, Stream>(
            new OpenKycDocumentQuery(documentId),
            ct
        );
        return result.Match<IActionResult>(
            stream => File(stream, "application/octet-stream", documentId.ToString("N")),
            failure => ToError(failure.Error)
        );
    }

    [HttpPost("cases/{caseId:guid}/documents")]
    [HttpPost("drafts/documents")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadDocument(
        [FromRoute] Guid? caseId,
        [FromForm] DocumentUpload upload,
        CancellationToken ct
    )
    {
        if (upload.File.Length > KycDocumentFilePolicy.MaxImageBytes)
            return ToError(
                Error.Validation(
                    "kyc.file_too_large",
                    "The image exceeds the 5 MB per-image limit."
                )
            );

        using var buffer = new MemoryStream((int)upload.File.Length);
        await upload.File.CopyToAsync(buffer, ct);
        var command = new UploadKycDocumentCommand(
            caseId,
            upload.Slot,
            upload.File.FileName,
            buffer.GetBuffer()
        );
        var result = await dispatcher.DispatchCommand<
            UploadKycDocumentCommand,
            UploadedKycDocument
        >(command, ct);
        return FromResult(result);
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMyKyc(CancellationToken ct)
    {
        var result = await dispatcher.DispatchQuery<GetMyKycQuery, MyKycDraft>(
            new GetMyKycQuery(),
            ct
        );
        return FromResult(result);
    }

    [HttpPost("drafts")]
    public async Task<IActionResult> SaveDraft(
        [FromBody] SaveKycDraftCommand command,
        CancellationToken ct
    )
    {
        var result = await dispatcher.DispatchCommand<SaveKycDraftCommand, SavedKycDraft>(
            command,
            ct
        );
        return FromResult(result);
    }

    [HttpPatch("cases/{caseId:guid}/draft")]
    public Task<IActionResult> EditDraft(
        [FromRoute] Guid caseId,
        [FromBody] SaveKycDraftCommand command,
        CancellationToken ct
    ) => SaveDraft(command with { CaseId = caseId }, ct);
}
