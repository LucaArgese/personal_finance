using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Cashflow.Ports;

/// <summary>Detects and persists an unambiguous internal-transfer pairing for one canonical transaction, returning no pair when matching is unsafe.</summary>
public interface ITransferDetector
{
    Task<InternalTransfer?> DetectAsync(Guid transactionId, CancellationToken cancellationToken);
}
