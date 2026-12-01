namespace PTS.Infrastructure.FileStorage;

internal interface IKycFileStorage
{
    Task WriteAsync(Guid key, Stream source, CancellationToken ct);
    void TryDelete(Guid key);
}
