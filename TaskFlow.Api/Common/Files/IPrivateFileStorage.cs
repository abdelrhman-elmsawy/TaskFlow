namespace TaskFlow.Api.Common.Files;

public sealed record StoredPrivateFile(string StorageKey, long SizeBytes, string Sha256);

public interface IPrivateFileStorage
{
    Task<StoredPrivateFile> SaveAsync(Stream source, long maxBytes, CancellationToken cancellationToken);
    Task<Stream?> OpenReadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}
