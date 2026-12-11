using System.Text;
using TaskFlow.Api.Infrastructure.Files;
using Xunit;

namespace TaskFlow.Api.Tests.Modules.Deliverables;

public sealed class PrivateFileStorageTests
{
    [Fact]
    public async Task SaveOpenAndDelete_UsesOpaquePrivateStorageKey()
    {
        var root = Path.Combine(Path.GetTempPath(), "taskflow-private-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalPrivateFileStorage(root, Path.Combine(Path.GetTempPath(), "taskflow-wwwroot"));
            var bytes = Encoding.UTF8.GetBytes("private deliverable content");
            await using var source = new MemoryStream(bytes);
            var saved = await storage.SaveAsync(source, 1024, CancellationToken.None);

            Assert.Matches("^[0-9a-f]{32}$", saved.StorageKey);
            Assert.Equal(bytes.Length, saved.SizeBytes);
            Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)), saved.Sha256);

            await using var opened = await storage.OpenReadAsync(saved.StorageKey, CancellationToken.None);
            Assert.NotNull(opened);
            using var reader = new MemoryStream();
            await opened!.CopyToAsync(reader);
            Assert.Equal(bytes, reader.ToArray());

            await storage.DeleteAsync(saved.StorageKey, CancellationToken.None);
            Assert.Null(await storage.OpenReadAsync(saved.StorageKey, CancellationToken.None));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public async Task SaveAsync_DeletesPartialFileWhenSizeLimitIsExceeded()
    {
        var root = Path.Combine(Path.GetTempPath(), "taskflow-private-tests", Guid.NewGuid().ToString("N"));
        try
        {
            var storage = new LocalPrivateFileStorage(root, null);
            await using var source = new MemoryStream(new byte[32]);
            await Assert.ThrowsAsync<InvalidDataException>(() =>
                storage.SaveAsync(source, 8, CancellationToken.None));
            Assert.Empty(Directory.GetFiles(root));
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

    [Fact]
    public void Constructor_RejectsStorageInsideWebRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "taskflow-webroot", Guid.NewGuid().ToString("N"));
        Assert.Throws<InvalidOperationException>(() => new LocalPrivateFileStorage(
            Path.Combine(root, "private"), root));
    }

    [Fact]
    public async Task OpenRead_RejectsPathTraversalKeys()
    {
        var root = Path.Combine(Path.GetTempPath(), "taskflow-private-tests", Guid.NewGuid().ToString("N"));
        var storage = new LocalPrivateFileStorage(root, null);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            storage.OpenReadAsync("../secret", CancellationToken.None));
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}
