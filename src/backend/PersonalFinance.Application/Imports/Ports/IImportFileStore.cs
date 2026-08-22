namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Stores transient import files behind opaque references and provides safe, idempotent deletion.</summary>
public interface IImportFileStore
{
    Task<string> SaveAsync(Stream content, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(string storageReference, CancellationToken cancellationToken);
    Task DeleteAsync(string storageReference, CancellationToken cancellationToken);
}
