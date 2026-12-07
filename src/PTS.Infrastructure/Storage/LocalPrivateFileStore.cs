using Microsoft.Extensions.Configuration;
using PTS.Application.Abstractions.Storage;

namespace PTS.Infrastructure.Storage;

public sealed class LocalPrivateFileStore(IConfiguration configuration) : IPrivateFileStore
{
    public async Task<string> WriteAsync(FileArea area, Stream content, CancellationToken ct)
    {
        var root = configuration["FileStorage:PrivateRoot"];
        if (string.IsNullOrWhiteSpace(root))
            root = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PTS",
                "PrivateFiles"
            );
        if (!Path.IsPathFullyQualified(root))
            throw new InvalidOperationException(
                "FileStorage:PrivateRoot must be an absolute path."
            );

        var folder = configuration[$"FileStorage:Folders:{area}"];
        if (
            string.IsNullOrEmpty(folder)
            || !folder.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
        )
            throw new InvalidOperationException(
                $"Configure a single folder name under FileStorage:Folders:{area}."
            );

        ct.ThrowIfCancellationRequested();
        var directory = Path.Combine(root, folder);
        Directory.CreateDirectory(directory);

        var reference = Guid.NewGuid().ToString("N");
        var path = Path.Combine(directory, reference);
        var file = new FileStream(
            path,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            81920,
            useAsync: true
        );
        try
        {
            await using (file)
                await content.CopyToAsync(file, ct);
        }
        catch
        {
            File.Delete(path);
            throw;
        }

        return $"{folder}/{reference}";
    }
}
