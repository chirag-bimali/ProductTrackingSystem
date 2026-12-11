using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycSubmissionRepository
{
    Task<Result<Unit>> SubmitOwnerAsync(Guid ownerId, Guid caseId, CancellationToken ct);
}
