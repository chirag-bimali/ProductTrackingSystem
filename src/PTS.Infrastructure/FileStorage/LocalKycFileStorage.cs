using Microsoft.Extensions.Logging;
using PTS.Application.Abstractions.FileStorage;

namespace PTS.Infrastructure.FileStorage;

internal sealed class LocalKycFileStorage(
    string? rootPath,
    string contentRootPath,
    string? webRootPath,
    ILogger<LocalKycFileStorage> logger
) : IKycFileStorage
{
    private readonly Lazy<string> _root = new(() =>
        ValidateRoot(rootPath, contentRootPath, webRootPath)
    );

    public async Task WriteAsync(Guid key, Stream source, CancellationToken ct)
    {
        var path = Path.Combine(_root.Value, key.ToString("N"));
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
        };
        if (OperatingSystem.IsWindows())
            Directory.CreateDirectory(_root.Value);
        else
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            Directory.CreateDirectory(
                _root.Value,
                UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute
            );
        }

        // A failed CreateNew did not acquire this key and must not delete a file at that path.
        var target = new FileStream(path, options);
        try
        {
            await using (target)
                await source.CopyToAsync(target, ct);
        }
        catch
        {
            TryDelete(key);
            throw;
        }
    }

    public Stream? OpenRead(Guid key)
    {
        try
        {
            return new FileStream(
                Path.Combine(_root.Value, key.ToString("N")),
                new FileStreamOptions
                {
                    Mode = FileMode.Open,
                    Access = FileAccess.Read,
                    Share = FileShare.Read,
                    Options = FileOptions.Asynchronous | FileOptions.SequentialScan,
                }
            );
        }
        catch (IOException exception)
            when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return null;
        }
    }

    public void TryDelete(Guid key)
    {
        try
        {
            File.Delete(Path.Combine(_root.Value, key.ToString("N")));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(
                exception,
                "Could not remove unreferenced KYC file {StorageKey}",
                key
            );
        }
    }

    private static string ValidateRoot(
        string? configuredRoot,
        string contentRootPath,
        string? webRootPath
    )
    {
        if (string.IsNullOrWhiteSpace(configuredRoot) || !Path.IsPathFullyQualified(configuredRoot))
            throw new InvalidOperationException(
                "KycStorage:RootPath must be an absolute path to a private directory."
            );

        var root = ResolveDirectory(configuredRoot);
        var contentRoot = ResolveDirectory(contentRootPath);
        var webRoot = ResolveDirectory(webRootPath ?? Path.Combine(contentRoot, "wwwroot"));
        var repositoryRoot = FindRepositoryRoot(contentRoot);
        if (
            Overlaps(root, contentRoot)
            || Overlaps(root, webRoot)
            || FindRepositoryRoot(root) is not null
            || (repositoryRoot is not null && Overlaps(root, repositoryRoot))
        )
        {
            throw new InvalidOperationException(
                "KycStorage:RootPath must be outside the repository, content root, and web root."
            );
        }

        return root;
    }

    private static string ResolveDirectory(string path)
    {
        var fullPath = Path.GetFullPath(path);
        var current = Path.GetPathRoot(fullPath)!;
        foreach (
            var part in fullPath[current.Length..]
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
        )
        {
            current = Path.Combine(current, part);
            if (
                Directory.Exists(current)
                && new DirectoryInfo(current).ResolveLinkTarget(returnFinalTarget: true)
                    is { } target
            )
                current = ResolveDirectory(target.FullName);
        }

        return current;
    }

    private static string? FindRepositoryRoot(string contentRoot)
    {
        for (
            var directory = new DirectoryInfo(contentRoot);
            directory is not null;
            directory = directory.Parent
        )
        {
            var git = Path.Combine(directory.FullName, ".git");
            if (
                Directory.Exists(git)
                || File.Exists(git)
                || File.Exists(Path.Combine(directory.FullName, "PTS.slnx"))
            )
                return directory.FullName;
        }

        return null;
    }

    private static bool Overlaps(string first, string second) =>
        Contains(first, second) || Contains(second, first);

    private static bool Contains(string parent, string path)
    {
        var relative = Path.GetRelativePath(parent, path);
        return !Path.IsPathRooted(relative)
            && relative != ".."
            && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
    }
}
