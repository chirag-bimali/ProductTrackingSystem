namespace PTS.Infrastructure.FileStorage;

internal interface IKycFileStorage
{
    Task WriteAsync(Guid key, Stream source, CancellationToken ct);
    Stream? OpenRead(Guid key);
    void TryDelete(Guid key);
}
