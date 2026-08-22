namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Submits one import for background execution using only its stable batch identifier.</summary>
public interface IImportJobSubmitter
{
    Task<string> SubmitAsync(Guid batchId, CancellationToken cancellationToken);
}
