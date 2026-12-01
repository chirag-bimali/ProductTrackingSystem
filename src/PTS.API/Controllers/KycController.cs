using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Features.Kyc;
using PTS.Application.Features.Kyc.SubmitRetailKyc;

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
}
