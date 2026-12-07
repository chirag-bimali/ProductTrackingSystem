using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PTS.Application.Abstractions.Messaging;
using PTS.Application.Features.Kyc.Commands.SaveKycDraft;

namespace PTS.API.Controllers;

[Authorize]
public sealed class KycController(IDispatcher dispatcher) : ApiControllerBase
{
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
