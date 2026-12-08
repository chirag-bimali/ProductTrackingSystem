using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Features.Kyc.Commands.RejectKyc;
using PTS.Application.Features.Kyc.Queries.GetApplicantReview;
using PTS.Application.Features.Kyc.Queries.GetReviewQueue;

namespace PTS.API.Controllers;

[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class KycReviewController(IDispatcher dispatcher) : ApiControllerBase
{
    public sealed record RejectRequest(uint ExpectedVersion, string Reason);

    [HttpPost("personal/{applicationId:guid}/reject")]
    public async Task<IActionResult> RejectPersonal(Guid applicationId, [FromBody] RejectRequest request, CancellationToken ct)
    {
        var command = new RejectKycCommand(applicationId, request.ExpectedVersion, request.Reason);
        return FromNoContent(await dispatcher.DispatchCommand<RejectKycCommand, Unit>(command, ct));
    }

    [HttpGet("queue")]
    public async Task<IActionResult> Queue(CancellationToken ct) =>
        FromResult(await dispatcher.DispatchQuery<GetReviewQueueQuery, List<ReviewQueueItem>>(new(), ct));

    [HttpGet("applicants/{userId:guid}")]
    public async Task<IActionResult> Applicant(Guid userId, CancellationToken ct) =>
        FromResult(await dispatcher.DispatchQuery<GetApplicantReviewQuery, ApplicantReview>(new(userId), ct));
}
