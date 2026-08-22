using PersonalFinance.Application.Abstractions;
using PersonalFinance.Application.Cashflow;
using PersonalFinance.Application.Cashflow.Ports;
using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Application.Tests.Cashflow;

internal sealed class InMemoryCashflowStore :
    IFamilyMemberRepository,
    IBankAccountRepository,
    ICategoryRepository,
    ITransactionRepository,
    IInternalTransferRepository,
    IUnitOfWork
{
    public List<FamilyMember> Members { get; } = [];
    public List<BankAccount> Accounts { get; } = [];
    public List<Category> Categories { get; } = [Category.CreateNotCategorized()];
    public List<Transaction> Transactions { get; } = [];
    public List<InternalTransfer> Transfers { get; } = [];
    public int SaveCount { get; private set; }

    public Task AddAsync(FamilyMember member, CancellationToken cancellationToken)
    {
        Members.Add(member);
        return Task.CompletedTask;
    }

    public Task<FamilyMember?> GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Members.SingleOrDefault(item => item.Id == id));

    public Task<IReadOnlyList<FamilyMember>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<FamilyMember>>(Members);

    public Task<bool> OwnsAccountsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Accounts.Any(account => account.OwnerIds.Contains(id)));

    public void Remove(FamilyMember member) => Members.Remove(member);

    Task IBankAccountRepository.AddAsync(BankAccount account, CancellationToken cancellationToken)
    {
        Accounts.Add(account);
        return Task.CompletedTask;
    }

    Task<BankAccount?> IBankAccountRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Accounts.SingleOrDefault(item => item.Id == id));

    Task<IReadOnlyList<BankAccount>> IBankAccountRepository.ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<BankAccount>>(Accounts);

    public Task<bool> ExistsAsync(BankProvider bank, Iban iban, Guid? excludingId, CancellationToken cancellationToken) =>
        Task.FromResult(Accounts.Any(account => account.Id != excludingId && account.Bank == bank && account.Iban == iban));

    public Task<bool> HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Transactions.Any(item => item.AccountId == id));

    public Task<bool> HasImportHistoryAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(false);

    public void Remove(BankAccount account) => Accounts.Remove(account);

    public Task AddAsync(Category category, CancellationToken cancellationToken)
    {
        Categories.Add(category);
        return Task.CompletedTask;
    }

    Task<Category?> ICategoryRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Categories.SingleOrDefault(item => item.Id == id));

    Task<IReadOnlyList<Category>> ICategoryRepository.ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Category>>(Categories);

    public Task<bool> NameExistsAsync(string normalizedName, Guid? parentId, Guid? excludingId, CancellationToken cancellationToken) =>
        Task.FromResult(Categories.Any(item => item.Id != excludingId && item.ParentId == parentId && item.NormalizedName == normalizedName));

    public Task<bool> HasChildrenAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Categories.Any(item => item.ParentId == id));

    Task<bool> ICategoryRepository.HasTransactionsAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Transactions.Any(item => item.CategoryId == id));

    public void Remove(Category category) => Categories.Remove(category);

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        Transactions.Add(transaction);
        return Task.CompletedTask;
    }

    Task<Transaction?> ITransactionRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Transactions.SingleOrDefault(item => item.Id == id));

    public Task<PagedResult<Transaction>> ListAsync(TransactionFilter filter, CancellationToken cancellationToken)
    {
        IEnumerable<Transaction> query = Transactions;
        if (filter.From.HasValue) query = query.Where(item => item.EffectiveDate >= filter.From);
        if (filter.To.HasValue) query = query.Where(item => item.EffectiveDate <= filter.To);
        if (filter.AccountId.HasValue) query = query.Where(item => item.AccountId == filter.AccountId);
        if (filter.OwnerId.HasValue) query = query.Where(item => Accounts.Any(account => account.Id == item.AccountId && account.OwnerIds.Contains(filter.OwnerId.Value)));
        if (filter.CategoryId.HasValue) query = query.Where(item => item.CategoryId == filter.CategoryId);
        if (filter.Type.HasValue) query = query.Where(item => item.Type == filter.Type);
        if (filter.Direction.HasValue) query = query.Where(item => item.Direction == filter.Direction);
        if (filter.Currency.HasValue) query = query.Where(item => item.ChargedCurrency == filter.Currency);
        if (!string.IsNullOrWhiteSpace(filter.Counterparty)) query = query.Where(item => item.Counterparty?.Contains(filter.Counterparty, StringComparison.OrdinalIgnoreCase) == true);
        query = (filter.SortBy.ToLowerInvariant(), filter.Descending) switch
        {
            ("amount", false) => query.OrderBy(item => item.ChargedAmount?.Amount).ThenBy(item => item.Id),
            ("amount", true) => query.OrderByDescending(item => item.ChargedAmount?.Amount).ThenBy(item => item.Id),
            ("counterparty", false) => query.OrderBy(item => item.Counterparty).ThenBy(item => item.Id),
            ("counterparty", true) => query.OrderByDescending(item => item.Counterparty).ThenBy(item => item.Id),
            ("id", false) => query.OrderBy(item => item.Id),
            ("id", true) => query.OrderByDescending(item => item.Id),
            (_, false) => query.OrderBy(item => item.EffectiveDate).ThenBy(item => item.Id),
            _ => query.OrderByDescending(item => item.EffectiveDate).ThenBy(item => item.Id)
        };
        var total = query.Count();
        var items = query.Skip((filter.Page - 1) * filter.PageSize).Take(filter.PageSize).ToArray();
        return Task.FromResult(new PagedResult<Transaction>(items, filter.Page, filter.PageSize, total));
    }

    public Task<Transaction?> FindByBankTransactionIdAsync(Guid accountId, string bankTransactionId, CancellationToken cancellationToken) =>
        Task.FromResult(Transactions.FirstOrDefault(item => item.AccountId == accountId && item.BankTransactionId == bankTransactionId));

    public Task<bool> FingerprintExistsAsync(Guid accountId, string fingerprint, int version, CancellationToken cancellationToken) =>
        Task.FromResult(Transactions.Any(item => item.AccountId == accountId && item.DuplicateFingerprint == fingerprint && item.FingerprintVersion == version));

    public Task<IReadOnlyList<Transaction>> FindTransferCandidatesAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        var candidates = Transactions.Where(candidate =>
            candidate.Id != transaction.Id &&
            candidate.AccountId != transaction.AccountId &&
            candidate.EffectiveDate == transaction.EffectiveDate &&
            candidate.Direction != transaction.Direction &&
            !candidate.InternalTransferId.HasValue &&
            candidate.Status == TransactionStatus.Valid &&
            (candidate.ChargedCurrency != transaction.ChargedCurrency || candidate.ChargedAmount == transaction.ChargedAmount)).ToArray();
        return Task.FromResult<IReadOnlyList<Transaction>>(candidates);
    }

    public byte[] GetConcurrencyToken(Transaction transaction) => BitConverter.GetBytes(transaction.Id.GetHashCode());

    public void SetExpectedConcurrencyToken(Transaction transaction, byte[] expectedToken)
    {
        if (!GetConcurrencyToken(transaction).SequenceEqual(expectedToken))
        {
            throw new ApplicationRuleException(ApplicationErrorCode.Concurrency, "The record changed after it was loaded. Reload it and retry.");
        }
    }

    public Task AddAsync(InternalTransfer transfer, CancellationToken cancellationToken)
    {
        Transfers.Add(transfer);
        return Task.CompletedTask;
    }

    Task<InternalTransfer?> IInternalTransferRepository.GetAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(Transfers.SingleOrDefault(item => item.Id == id));

    public void Remove(InternalTransfer transfer) => Transfers.Remove(transfer);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
