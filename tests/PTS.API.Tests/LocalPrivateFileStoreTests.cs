using Microsoft.Extensions.Configuration;
using PTS.Application.Abstractions.Storage;
using PTS.Infrastructure.Storage;
using Xunit;

namespace PTS.API.Tests;

public sealed class LocalPrivateFileStoreTests : IDisposable
{
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("pts-storage-");

    private IPrivateFileStore CreateStore(string kycFolder = "identity") =>
        new LocalPrivateFileStore(new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["FileStorage:PrivateRoot"] = root.FullName,
                ["FileStorage:Folders:Kyc"] = kycFolder,
                ["FileStorage:Folders:Invoice"] = "billing"
            }).Build());

    [Theory]
    [InlineData(FileArea.Kyc, "identity")]
    [InlineData(FileArea.Invoice, "billing")]
    public async Task Writes_unique_relative_keys_under_the_configured_folder(FileArea area, string folder)
    {
        var store = CreateStore();
        byte[] bytes = [2, 5, 8];
        using var source = new MemoryStream(bytes);
        var key = await store.WriteAsync(area, source, default);
        source.Position = 0;
        var second = await store.WriteAsync(area, source, default);

        Assert.NotEqual(key, second);
        Assert.Matches($"^{folder}/[a-f0-9]{{32}}$", key);
        Assert.Equal(bytes, await File.ReadAllBytesAsync(Path.Combine(root.FullName, key)));
    }

    [Fact]
    public async Task Removes_partial_file_when_copy_fails()
    {
        using var source = new FailingSource();
        await Assert.ThrowsAsync<IOException>(() => CreateStore().WriteAsync(FileArea.Kyc, source, default));
        Assert.Empty(root.EnumerateFiles("*", SearchOption.AllDirectories));
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/absolute")]
    public async Task Rejects_invalid_folder_mapping(string folder)
    {
        using var source = new MemoryStream();
        await Assert.ThrowsAsync<InvalidOperationException>(() => CreateStore(folder).WriteAsync(FileArea.Kyc, source, default));
    }

    public void Dispose() => root.Delete(recursive: true);

    private sealed class FailingSource : MemoryStream
    {
        public override async Task CopyToAsync(Stream destination, int bufferSize, CancellationToken ct)
        {
            await destination.WriteAsync(new byte[] { 42 }, ct);
            throw new IOException("Interrupted source.");
        }
    }
}
