using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;
using PTS.Application.Features.Kyc.Commands.ApproveKyc;
using PTS.Application.Features.Kyc.Commands.RejectKyc;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycReviewWriter
{
    Task<Result<Unit>> ApproveAsync(Guid reviewerId, ApproveKycCommand command, CancellationToken ct);
    Task<Result<Unit>> RejectAsync(Guid reviewerId, RejectKycCommand command, CancellationToken ct);
}
