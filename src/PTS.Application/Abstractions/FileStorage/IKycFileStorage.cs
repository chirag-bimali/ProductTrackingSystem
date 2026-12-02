namespace PTS.Application.Abstractions.FileStorage;

public interface IKycFileStorage
{
    Task WriteAsync(Guid key, Stream source, CancellationToken ct);
    Stream? OpenRead(Guid key);
    void TryDelete(Guid key);
}
