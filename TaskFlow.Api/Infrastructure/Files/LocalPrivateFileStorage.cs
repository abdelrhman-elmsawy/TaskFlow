using System.Security.Cryptography;
using TaskFlow.Api.Common.Files;

namespace TaskFlow.Api.Infrastructure.Files;

public sealed class LocalPrivateFileStorage : IPrivateFileStorage
{
    private readonly string rootPath;

    public LocalPrivateFileStorage(string rootPath, string? webRootPath)
    {
        this.rootPath = Path.GetFullPath(rootPath);
        if (!string.IsNullOrWhiteSpace(webRootPath))
        {
            var webRoot = Path.GetFullPath(webRootPath);
            var relative = Path.GetRelativePath(webRoot, this.rootPath);
            if (relative != ".." && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !Path.IsPathRooted(relative))
                throw new InvalidOperationException("Private file storage must be outside the web root.");
        }
        Directory.CreateDirectory(this.rootPath);
    }

    public async Task<StoredPrivateFile> SaveAsync(Stream source, long maxBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.CanRead) throw new ArgumentException("Source stream must be readable.", nameof(source));
        if (maxBytes <= 0) throw new ArgumentOutOfRangeException(nameof(maxBytes));

        var key = Guid.NewGuid().ToString("N");
        var path = GetPath(key);
        long total = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        try
        {
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None,
                64 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var buffer = new byte[64 * 1024];
            while (true)
            {
                var read = await source.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                if (read == 0) break;
                total += read;
                if (total > maxBytes) throw new InvalidDataException($"File exceeds the {maxBytes}-byte limit.");
                hash.AppendData(buffer, 0, read);
                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
            if (total == 0) throw new InvalidDataException("Empty files are not accepted.");
            await target.FlushAsync(cancellationToken);
            return new StoredPrivateFile(key, total, Convert.ToHexString(hash.GetHashAndReset()));
        }
        catch
        {
            if (File.Exists(path)) File.Delete(path);
            throw;
        }
    }

    public Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(storageKey);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 64 * 1024,
                FileOptions.Asynchronous | FileOptions.SequentialScan)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetPath(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetPath(string storageKey)
    {
        if (!Guid.TryParseExact(storageKey, "N", out _))
            throw new ArgumentException("Invalid private storage key.", nameof(storageKey));
        return Path.Combine(rootPath, storageKey);
    }
}
