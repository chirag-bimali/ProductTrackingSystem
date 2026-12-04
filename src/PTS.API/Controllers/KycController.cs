using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.API.Contracts.Kyc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Commands.DecidePersonalKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using PTS.Application.Features.Kyc.Queries.DownloadKycEvidence;
using PTS.Application.Features.Kyc.Queries.GetKycReviewDetail;
using PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;
using PTS.Application.Features.Kyc.Queries.GetKycSubmissionReceipt;

namespace PTS.API.Controllers;

[Authorize]
[ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
public sealed class KycController(IDispatcher dispatcher) : ApiControllerBase
{
    [HttpPost("submissions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(RetailKycUploadLimits.MaximumRequestBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = RetailKycUploadLimits.MaximumRequestBytes)]
    public async Task<IActionResult> Submit([FromForm] RetailKycFields fields, CancellationToken ct)
    {
        var form = await Request.ReadFormAsync(ct);
        var uploads = form
            .Files.Select(file => new KycUpload(
                file.Name,
                file.FileName,
                file.Length,
                file.OpenReadStream
            ))
            .ToList();
        var result = await dispatcher.DispatchCommand<SubmitRetailKycCommand, KycSubmissionReceipt>(
            new(fields, uploads),
            ct
        );

        return FromCreated(
            result,
            receipt =>
                Url.Action(nameof(GetReceipt), new { reference = receipt.SubmissionReference })!
        );
    }

    [HttpGet("submissions/{reference:guid}")]
    public async Task<IActionResult> GetReceipt(Guid reference, CancellationToken ct)
    {
        var result = await dispatcher.DispatchQuery<
            GetKycSubmissionReceiptQuery,
            KycSubmissionReceipt
        >(new(reference), ct);
        return FromResult(result);
    }

    [HttpGet("review/submissions")]
    public async Task<IActionResult> GetReviewQueue(
        [FromQuery] GetKycReviewQueueQuery query,
        CancellationToken ct
    ) =>
        FromResult(
            await dispatcher.DispatchQuery<GetKycReviewQueueQuery, KycReviewQueue>(query, ct)
        );

    [HttpGet("review/submissions/{reference:guid}")]
    public async Task<IActionResult> GetReviewDetail(Guid reference, CancellationToken ct) =>
        FromResult(
            await dispatcher.DispatchQuery<GetKycReviewDetailQuery, KycReviewDetail>(
                new(reference),
                ct
            )
        );

    [HttpPost("review/submissions/{reference:guid}/personal/{applicationId:guid}/decision")]
    public async Task<IActionResult> DecidePersonalKyc(
        Guid reference,
        Guid applicationId,
        [FromBody] PersonalKycDecisionRequest request,
        CancellationToken ct
    ) =>
        FromNoContent(
            await dispatcher.DispatchCommand<DecidePersonalKycCommand, Unit>(
                new(reference, applicationId, request.Decision, request.RejectionReason),
                ct
            )
        );

    [HttpGet(
        "submissions/{reference:guid}/documents/{documentId:guid}/pages/{pageNumber:int:min(1)}"
    )]
    public async Task<IActionResult> DownloadEvidence(
        Guid reference,
        Guid documentId,
        int pageNumber,
        CancellationToken ct
    )
    {
        var result = await dispatcher.DispatchQuery<DownloadKycEvidenceQuery, KycEvidenceFile>(
            new(reference, documentId, pageNumber),
            ct
        );

        return result.Match<IActionResult>(
            evidence =>
            {
                var extension = evidence.ContentType switch
                {
                    "application/pdf" => "pdf",
                    "image/jpeg" => "jpg",
                    "image/png" => "png",
                    _ => "bin",
                };
                Response.Headers.XContentTypeOptions = "nosniff";
                return File(
                    evidence.Content,
                    evidence.ContentType,
                    $"kyc-evidence-{pageNumber}.{extension}"
                );
            },
            error => ToError(error.Error)
        );
    }
}
