namespace PersonalFinance.Application.Imports.Ports;

/// <summary>Records import-job submission intent transactionally using only a stable batch identifier.</summary>
public interface IImportJobOutbox
{
    Task AddImportJobAsync(Guid batchId, CancellationToken cancellationToken);
}
