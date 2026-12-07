namespace PTS.Application.Abstractions.Storage;

public interface IPrivateFileStore
{
    // The caller owns the stream. The returned key is relative to the private root.
    Task<string> WriteAsync(FileArea area, Stream content, CancellationToken ct);
}
