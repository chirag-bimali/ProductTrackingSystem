using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.ApproveKyc;
using PTS.Application.Features.Kyc.Commands.RejectKyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycReviewWriter
{
    Task<Result<Unit>> ApprovePersonalAsync(Guid reviewerId, ApproveKycCommand command, CancellationToken ct);
    Task<Result<Unit>> RejectPersonalAsync(Guid reviewerId, RejectKycCommand command, CancellationToken ct);
}
