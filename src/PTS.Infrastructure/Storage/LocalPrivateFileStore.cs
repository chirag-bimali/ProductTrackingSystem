using Microsoft.Extensions.Configuration;
using PTS.Application.Abstractions.Storage;

namespace PTS.Infrastructure.Storage;

public sealed class LocalPrivateFileStore(IConfiguration configuration) : IPrivateFileStore
{
    private string GetRoot()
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

        return root;
    }

    private static bool IsFolder(string? folder) =>
        !string.IsNullOrEmpty(folder) && folder.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private string? ResolveKey(string key)
    {
        var parts = key.Split('/');
        if (parts.Length != 2 || !IsFolder(parts[0]) || parts[1].Length != 32 || !Guid.TryParseExact(parts[1], "N", out _))
            return null;

        return Path.Combine(GetRoot(), parts[0], parts[1]);
    }

    public void Discard(string key)
    {
        var path = ResolveKey(key) ?? throw new ArgumentException("Invalid private file key.", nameof(key));
        File.Delete(path);
    }

    public Stream? OpenRead(string key)
    {
        var path = ResolveKey(key);
        if (path is null)
            return null;

        try
        {
            return File.OpenRead(path);
        }
        catch (IOException ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public async Task<string> WriteAsync(FileArea area, Stream content, CancellationToken ct)
    {
        var root = GetRoot();
        var folder = configuration[$"FileStorage:Folders:{area}"];
        if (!IsFolder(folder))
            throw new InvalidOperationException(
                $"Configure a single folder name under FileStorage:Folders:{area}."
            );

        ct.ThrowIfCancellationRequested();
        var directory = Path.Combine(root, folder!);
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
