using PTS.Application.Abstractions.Messaging;
using PTS.Application.Common.Response;

namespace PTS.Application.Abstractions.Persistence;

public interface IKycSubmissionRepository
{
    Task<Result<Unit>> SubmitCollectorAsync(Guid ownerId, Guid caseId, CancellationToken ct);
}
