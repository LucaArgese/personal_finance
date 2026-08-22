namespace PersonalFinance.Domain.Cashflow;

public sealed class Transaction
{
    private readonly List<string> validationErrors = [];

    private Transaction(
        Guid id,
        Guid importBatchId,
        int sourceRowNumber,
        TransactionDetails details,
        Currency accountCurrency,
        string? bankTransactionId,
        string duplicateFingerprint,
        int fingerprintVersion,
        string? rawCsvRow,
        IEnumerable<string>? sourceErrors)
    {
        if (id == Guid.Empty || importBatchId == Guid.Empty)
        {
            throw new DomainRuleException("Transaction and import batch IDs cannot be empty.");
        }

        if (sourceRowNumber < 1)
        {
            throw new DomainRuleException("Source row number must be positive.");
        }

        if (string.IsNullOrWhiteSpace(duplicateFingerprint) || fingerprintVersion < 1)
        {
            throw new DomainRuleException("A versioned duplicate fingerprint is required.");
        }

        Id = id;
        ImportBatchId = importBatchId;
        SourceRowNumber = sourceRowNumber;
        BankTransactionId = normalizeOptional(bankTransactionId);
        DuplicateFingerprint = duplicateFingerprint;
        FingerprintVersion = fingerprintVersion;
        RawCsvRow = rawCsvRow;
        apply(details);
        evaluate(accountCurrency, sourceErrors);
    }

    private Transaction()
    {
        DuplicateFingerprint = string.Empty;
    }

    public Guid Id { get; private set; }

    public Guid ImportBatchId { get; private set; }

    public int SourceRowNumber { get; private set; }

    public Guid AccountId { get; private set; }

    public DateOnly? EffectiveDate { get; private set; }

    public Money? ChargedAmount { get; private set; }

    public Currency? ChargedCurrency { get; private set; }

    public TransactionDirection? Direction { get; private set; }

    public TransactionType? Type { get; private set; }

    public Money? OriginalAmount { get; private set; }

    public Currency? OriginalCurrency { get; private set; }

    public string? Counterparty { get; private set; }

    public string? BankReference { get; private set; }

    public string? Notes { get; private set; }

    public Guid? CategoryId { get; private set; }

    public TransactionStatus Status { get; private set; }

    public string? BankTransactionId { get; private set; }

    public string DuplicateFingerprint { get; private set; }

    public int FingerprintVersion { get; private set; }

    public string? RawCsvRow { get; private set; }

    public Guid? InternalTransferId { get; private set; }

    public IReadOnlyList<string> ValidationErrors => validationErrors;

    public static Transaction Import(
        Guid id,
        Guid importBatchId,
        int sourceRowNumber,
        TransactionDetails details,
        Currency accountCurrency,
        string? bankTransactionId,
        string duplicateFingerprint,
        int fingerprintVersion,
        string? rawCsvRow,
        IEnumerable<string>? sourceErrors = null) =>
        new(id, importBatchId, sourceRowNumber, details, accountCurrency, bankTransactionId, duplicateFingerprint, fingerprintVersion, rawCsvRow, sourceErrors);

    public void Correct(TransactionDetails details, Currency accountCurrency)
    {
        apply(details);
        evaluate(accountCurrency, null);
    }

    public void AssignCategory(Guid categoryId, bool categoryIsActive)
    {
        if (Type == TransactionType.Transfer)
        {
            throw new DomainRuleException("Transfer transactions cannot have a category.");
        }

        if (categoryId == Guid.Empty || !categoryIsActive)
        {
            throw new DomainRuleException("An active category is required.");
        }

        CategoryId = categoryId;
    }

    public void RestoreValidationErrors(IEnumerable<string> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        if (Status != TransactionStatus.NeedsReview) throw new DomainRuleException("Only review transactions can restore validation errors.");
        validationErrors.Clear();
        validationErrors.AddRange(errors.Where(error => !string.IsNullOrWhiteSpace(error)).Select(error => error.Trim()));
    }

    internal void AttachTransfer(Guid transferId)
    {
        if (InternalTransferId.HasValue)
        {
            throw new DomainRuleException("A transaction cannot belong to more than one internal transfer.");
        }

        InternalTransferId = transferId;
        Type = TransactionType.Transfer;
        CategoryId = null;
    }

    internal void DetachTransfer(TransactionType restoredType)
    {
        if (restoredType == TransactionType.Transfer)
        {
            throw new DomainRuleException("An unlinked transaction must be restored to income or expense.");
        }

        InternalTransferId = null;
        Type = restoredType;
        CategoryId = Category.NotCategorizedId;
    }

    private void apply(TransactionDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);
        AccountId = details.AccountId;
        EffectiveDate = details.EffectiveDate;
        ChargedAmount = details.ChargedAmount;
        ChargedCurrency = details.ChargedCurrency;
        Direction = details.Direction;
        Type = details.Type;
        OriginalAmount = details.OriginalAmount;
        OriginalCurrency = details.OriginalCurrency;
        Counterparty = normalizeOptional(details.Counterparty);
        BankReference = normalizeOptional(details.BankReference);
        Notes = normalizeOptional(details.Notes);
        CategoryId = details.CategoryId;
    }

    /// <summary>Evaluates parsed or corrected fields and promotes only complete, financially meaningful records.</summary>
    private void evaluate(Currency accountCurrency, IEnumerable<string>? sourceErrors)
    {
        validationErrors.Clear();

        if (sourceErrors is not null)
        {
            validationErrors.AddRange(sourceErrors.Where(error => !string.IsNullOrWhiteSpace(error)).Select(error => error.Trim()));
        }

        if (AccountId == Guid.Empty) validationErrors.Add("Account is required.");
        if (!EffectiveDate.HasValue) validationErrors.Add("Effective date is required.");
        if (!ChargedAmount.HasValue || ChargedAmount.Value.Amount == 0) validationErrors.Add("Charged amount must be greater than zero.");
        if (!ChargedCurrency.HasValue) validationErrors.Add("Charged currency is required.");
        if (ChargedCurrency.HasValue && ChargedCurrency != accountCurrency) validationErrors.Add("Charged currency must match the account currency.");
        if (!Direction.HasValue) validationErrors.Add("Direction is required.");
        if (!Type.HasValue) validationErrors.Add("Transaction type is required.");
        if (OriginalAmount.HasValue != OriginalCurrency.HasValue) validationErrors.Add("Original amount and currency must be supplied together.");

        if (validationErrors.Count > 0)
        {
            Status = TransactionStatus.NeedsReview;
            return;
        }

        if (Type == TransactionType.Transfer)
        {
            CategoryId = null;
        }
        else
        {
            CategoryId ??= Category.NotCategorizedId;
        }

        Status = TransactionStatus.Valid;
        RawCsvRow = null;
    }

    private static string? normalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrEmpty(normalized) ? null : normalized;
    }
}
