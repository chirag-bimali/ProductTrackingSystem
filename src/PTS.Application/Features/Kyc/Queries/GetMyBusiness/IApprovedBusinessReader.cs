namespace PTS.Application.Features.Kyc.Queries.GetMyBusiness;

public interface IApprovedBusinessReader
{
    Task<ActiveBusiness?> FindAsync(Guid ownerId, CancellationToken ct);
}
