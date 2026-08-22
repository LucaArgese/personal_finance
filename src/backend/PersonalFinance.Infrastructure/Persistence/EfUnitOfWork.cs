using Microsoft.EntityFrameworkCore;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class EfUnitOfWork(CashflowDbContext context, BankAccountRepository accounts, TransactionRepository transactions, ImportBatchRepository batches) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            batches.TrackNewAttempts();
            await accounts.SynchronizeOwnersAsync(cancellationToken);
            await transactions.SynchronizeValidationErrorsAsync(cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Concurrency, "The record changed after it was loaded. Reload it and retry.");
        }
        catch (DbUpdateException exception) when (isUniqueConstraintViolation(exception))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "The requested data conflicts with an existing record.");
        }
    }

    /// <summary>Recognizes SQL Server duplicate-key errors without coupling the application contract to provider exceptions.</summary>
    private static bool isUniqueConstraintViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            var number = current.GetType().GetProperty("Number")?.GetValue(current);
            if (number is 2601 or 2627) return true;
        }

        return false;
    }
}
