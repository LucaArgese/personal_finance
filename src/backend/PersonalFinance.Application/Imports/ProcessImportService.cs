using System.Security.Cryptography;
using System.Text;
using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Application.Imports.Ports;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Application.Imports;

public sealed class ProcessImportService(
    IImportBatchRepository batches,
    IBankAccountRepository accounts,
    ITransactionRepository transactions,
    IImportFileStore files,
    IBankStatementParserResolver parsers,
    ITransferDetector transfers,
    IIdentifierGenerator identifiers,
    IClock clock,
    IUnitOfWork unitOfWork)
{
    public async Task ProcessAsync(Guid batchId, CancellationToken cancellationToken)
    {
        var batch = await batches.GetAsync(batchId, cancellationToken)
            ?? throw new ApplicationRuleException(ApplicationErrorCode.NotFound, $"Import batch '{batchId}' was not found.");

        if (batch.Status == ImportBatchStatus.Completed)
        {
            await finishFileCleanup(batch, cancellationToken);
            return;
        }

        if (batch.Status != ImportBatchStatus.Queued)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Conflict, "Only a queued import batch can be processed.");
        }

        batch.StartAttempt(identifiers.NewId(), clock.UtcNow);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        IReadOnlyList<Transaction> addedTransactions;
        try
        {
            addedTransactions = await processStatement(batch, cancellationToken);
        }
        catch (Exception exception)
        {
            batch.FailAttempt(clock.UtcNow, sanitize(exception.Message));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }

        // Canonical movements must exist durably before transfer matching queries for counterparts.
        foreach (var transaction in addedTransactions.Where(item => item.Status == TransactionStatus.Valid))
        {
            await transfers.DetectAsync(transaction.Id, cancellationToken);
        }

        await finishFileCleanup(batch, cancellationToken);
    }

    /// <summary>Parses and stages one statement, completing all canonical state in a single application transaction.</summary>
    private async Task<IReadOnlyList<Transaction>> processStatement(ImportBatch batch, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(batch.AccountId, cancellationToken)
            ?? throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The import account no longer exists.");
        await using var content = await files.OpenReadAsync(batch.StorageReference, cancellationToken);
        var statement = await parsers.Resolve(batch.Bank).ParseAsync(content, cancellationToken);
        verifyIban(statement.Iban, account.Iban);

        var added = new List<Transaction>();
        var duplicates = 0;
        var conflicts = 0;
        foreach (var row in statement.Rows)
        {
            var details = row.Details with { AccountId = account.Id };
            var fingerprint = createFingerprint(batch.Id, row, details);
            var bankTransactionId = normalizeOptional(row.BankTransactionId);
            if (await transactions.FingerprintExistsAsync(account.Id, fingerprint, DuplicateFingerprint.CurrentVersion, cancellationToken))
            {
                duplicates++;
                continue;
            }

            var existingStableIdentity = bankTransactionId is null
                ? null
                : await transactions.FindByBankTransactionIdAsync(account.Id, bankTransactionId, cancellationToken);
            var isConflict = existingStableIdentity is not null;
            var sourceErrors = isConflict
                ? row.Errors.Concat(["The bank transaction ID already exists with materially different financial data."]).ToArray()
                : row.Errors;

            var transaction = Transaction.Import(
                identifiers.NewId(), batch.Id, row.RowNumber, details, account.BalanceCurrency,
                bankTransactionId, fingerprint, DuplicateFingerprint.CurrentVersion, row.RawCsvRow, sourceErrors);
            await transactions.AddAsync(transaction, cancellationToken);
            added.Add(transaction);
            if (isConflict)
            {
                conflicts++;
            }
        }

        var effectiveDates = statement.Rows.Select(row => row.Details.EffectiveDate).OfType<DateOnly>().ToArray();
        var reconciliation = await addCheckpointsAndReconcile(batch, account, statement, added, cancellationToken);
        var valid = added.Count(item => item.Status == TransactionStatus.Valid);
        var review = added.Count - valid - conflicts;
        var outcome = reconciliation == ReconciliationStatus.Mismatch
            ? "Imported with a balance reconciliation warning."
            : review + conflicts > 0 ? "Imported with review items." : "Imported successfully.";

        batch.Complete(
            clock.UtcNow, statement.Rows.Count, valid, review, duplicates, conflicts,
            effectiveDates.Length == 0 ? null : effectiveDates.Min(),
            effectiveDates.Length == 0 ? null : effectiveDates.Max(),
            reconciliation, outcome);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return added;
    }

    private async Task<ReconciliationStatus> addCheckpointsAndReconcile(
        ImportBatch batch,
        BankAccount account,
        ParsedStatement statement,
        IReadOnlyCollection<Transaction> added,
        CancellationToken cancellationToken)
    {
        var dates = statement.Rows.Select(row => row.Details.EffectiveDate).OfType<DateOnly>().ToArray();
        if (!statement.OpeningBalance.HasValue || !statement.ClosingBalance.HasValue
            || !statement.BalanceCurrency.HasValue || statement.BalanceCurrency != account.BalanceCurrency
            || dates.Length == 0)
        {
            return ReconciliationStatus.Unavailable;
        }

        await batches.AddCheckpointAsync(BalanceCheckpoint.Create(
            identifiers.NewId(), batch.Id, account.Id, dates.Min(), statement.OpeningBalance.Value,
            account.BalanceCurrency, true), cancellationToken);
        await batches.AddCheckpointAsync(BalanceCheckpoint.Create(
            identifiers.NewId(), batch.Id, account.Id, dates.Max(), statement.ClosingBalance.Value,
            account.BalanceCurrency, false), cancellationToken);

        var calculatedClosing = statement.OpeningBalance.Value + added.Sum(CashflowCalculator.BalanceEffect);
        return calculatedClosing == statement.ClosingBalance.Value
            ? ReconciliationStatus.Reconciled
            : ReconciliationStatus.Mismatch;
    }

    private async Task finishFileCleanup(ImportBatch batch, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(batch.StorageReference))
        {
            return;
        }

        await files.DeleteAsync(batch.StorageReference, cancellationToken);
        batch.MarkFileDeleted();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void verifyIban(string? csvIban, Iban accountIban)
    {
        if (!string.IsNullOrWhiteSpace(csvIban) && new Iban(csvIban) != accountIban)
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Validation, "The statement IBAN does not match the selected account.");
        }
    }

    private static string createFingerprint(Guid batchId, ParsedStatementRow row, TransactionDetails details)
    {
        if (details.EffectiveDate.HasValue && details.ChargedAmount.HasValue && details.ChargedCurrency.HasValue)
        {
            return DuplicateFingerprint.Create(
                details.AccountId, details.EffectiveDate.Value, details.ChargedAmount.Value,
                details.ChargedCurrency.Value, details.Counterparty, details.BankReference);
        }

        // Incomplete review rows still require a deterministic identity without pretending missing financial fields are canonical.
        var fallback = $"{batchId:N}:{row.RowNumber}:{row.RawCsvRow}";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(fallback)));
    }

    private static string? normalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }

    private static string sanitize(string message)
    {
        var singleLine = string.Join(' ', message.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)).Trim();
        return singleLine.Length <= 500 ? singleLine : singleLine[..500];
    }
}
