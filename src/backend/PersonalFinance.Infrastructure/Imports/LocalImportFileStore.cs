using System.Diagnostics.CodeAnalysis;
using PersonalFinance.Application.Imports.Ports;

namespace PersonalFinance.Infrastructure.Imports;

public sealed class LocalImportFileStore : IImportFileStore
{
    private const string FileExtension = ".csv";
    private readonly string root;

    public LocalImportFileStore(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        this.root = Path.GetFullPath(root);
        Directory.CreateDirectory(this.root);
    }

    [SuppressMessage("Performance", "CA1849:Call async methods when in an async method", Justification = "The final synchronous flush requests an OS flush-to-disk guarantee that FlushAsync does not provide.")]
    public async Task<string> SaveAsync(Stream content, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        var reference = $"{Guid.NewGuid():N}{FileExtension}";
        var destination = resolve(reference);
        var temporary = destination + ".uploading";
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await content.CopyToAsync(output, cancellationToken);
                await output.FlushAsync(cancellationToken);
                output.Flush(flushToDisk: true);
            }

            File.Move(temporary, destination);
            return reference;
        }
        catch
        {
            deleteIfPresent(temporary);
            throw;
        }
    }

    public Task<Stream> OpenReadAsync(string storageReference, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream stream = new FileStream(resolve(storageReference), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storageReference, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        deleteIfPresent(resolve(storageReference));
        return Task.CompletedTask;
    }

    /// <summary>Accepts only adapter-generated leaf references and verifies the resolved path remains directly beneath the configured root.</summary>
    private string resolve(string storageReference)
    {
        if (string.IsNullOrWhiteSpace(storageReference) || Path.GetFileName(storageReference) != storageReference ||
            !storageReference.EndsWith(FileExtension, StringComparison.Ordinal) ||
            !Guid.TryParseExact(storageReference[..^FileExtension.Length], "N", out _))
        {
            throw new ArgumentException("The import storage reference is invalid.", nameof(storageReference));
        }

        var path = Path.GetFullPath(Path.Combine(root, storageReference));
        if (!string.Equals(Path.GetDirectoryName(path), root, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("The import storage reference escapes the configured root.", nameof(storageReference));
        }

        return path;
    }

    private static void deleteIfPresent(string path)
    {
        if (File.Exists(path)) File.Delete(path);
    }
}
