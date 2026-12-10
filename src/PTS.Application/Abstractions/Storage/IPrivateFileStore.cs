namespace PTS.Application.Abstractions.Storage;

public interface IPrivateFileStore
{
    // The caller owns the stream. The returned key is relative to the private root.
    Task<string> WriteAsync(FileArea area, Stream content, CancellationToken ct);
    // Returns null if the object is missing. The caller owns the returned stream.
    Stream? OpenRead(string key);
    // Discard a newly written file that was never published in the database.
    void Discard(string key);
}
