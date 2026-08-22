using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonalFinance.Domain.Cashflow;
using PersonalFinance.Domain.Imports;

namespace PersonalFinance.Infrastructure.Persistence;

public sealed class CashflowDbContext(DbContextOptions<CashflowDbContext> options) : DbContext(options)
{
    public DbSet<FamilyMember> FamilyMembers => Set<FamilyMember>();
    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankAccountOwnerRecord> BankAccountOwners => Set<BankAccountOwnerRecord>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<TransactionValidationErrorRecord> TransactionValidationErrors => Set<TransactionValidationErrorRecord>();
    public DbSet<InternalTransfer> InternalTransfers => Set<InternalTransfer>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportAttempt> ImportAttempts => Set<ImportAttempt>();
    public DbSet<BalanceCheckpoint> BalanceCheckpoints => Set<BalanceCheckpoint>();
    public DbSet<ImportJobOutboxRecord> ImportJobOutbox => Set<ImportJobOutboxRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        configureMembers(modelBuilder);
        configureAccounts(modelBuilder);
        configureCategories(modelBuilder);
        configureTransactions(modelBuilder);
        configureTransfers(modelBuilder);
        configureImports(modelBuilder);
    }

    /// <summary>Maps household-member identity and concurrency in the Cashflow-owned schema.</summary>
    private static void configureMembers(ModelBuilder modelBuilder)
    {
        var member = modelBuilder.Entity<FamilyMember>();
        member.ToTable("FamilyMembers", "cashflow");
        member.HasKey(item => item.Id);
        member.Property(item => item.DisplayName).HasMaxLength(100).IsRequired();
        member.Property<byte[]>("Version").IsRowVersion();
    }

    /// <summary>Maps bank accounts and normalized owner membership without persisting the domain collection as JSON.</summary>
    private static void configureAccounts(ModelBuilder modelBuilder)
    {
        var ibanConverter = new ValueConverter<Iban, string>(iban => iban.Value, value => new Iban(value));
        var account = modelBuilder.Entity<BankAccount>();
        account.ToTable("BankAccounts", "cashflow");
        account.HasKey(item => item.Id);
        account.Property(item => item.Bank).HasConversion<string>().HasMaxLength(20).IsRequired();
        account.Property(item => item.Iban).HasConversion(ibanConverter).HasMaxLength(34).IsRequired();
        account.Property(item => item.BalanceCurrency).HasConversion<string>().HasMaxLength(3).IsRequired();
        account.Ignore(item => item.OwnerIds);
        account.Property<byte[]>("Version").IsRowVersion();
        account.HasIndex(item => new { item.Bank, item.Iban }).IsUnique();

        var owner = modelBuilder.Entity<BankAccountOwnerRecord>();
        owner.ToTable("BankAccountOwners", "cashflow");
        owner.HasKey(item => new { item.AccountId, item.MemberId });
        owner.HasOne<BankAccount>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Cascade);
        owner.HasOne<FamilyMember>().WithMany().HasForeignKey(item => item.MemberId).OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>Maps the two-level category hierarchy and protected-system metadata.</summary>
    private static void configureCategories(ModelBuilder modelBuilder)
    {
        var category = modelBuilder.Entity<Category>();
        category.ToTable("Categories", "cashflow", table =>
            table.HasCheckConstraint("CK_Categories_NotSelfParent", "[ParentId] IS NULL OR [ParentId] <> [Id]"));
        category.HasKey(item => item.Id);
        category.Property(item => item.Name).HasMaxLength(100).IsRequired();
        category.Property(item => item.NormalizedName).HasMaxLength(100).IsRequired();
        category.HasOne<Category>().WithMany().HasForeignKey(item => item.ParentId).OnDelete(DeleteBehavior.Restrict);
        category.HasIndex(item => new { item.ParentId, item.NormalizedName }).IsUnique();
        category.Property<byte[]>("Version").IsRowVersion();
        category.HasData(DefaultCategorySeed.Records);
    }

    /// <summary>Maps financial movements, provenance, review errors, duplicate identities, precision, and concurrency.</summary>
    private static void configureTransactions(ModelBuilder modelBuilder)
    {
        var nullableMoney = new ValueConverter<Money?, decimal?>(
            money => money.HasValue ? money.Value.Amount : null,
            value => value.HasValue ? new Money(value.Value) : null);
        var transaction = modelBuilder.Entity<Transaction>();
        transaction.ToTable("Transactions", "cashflow", table =>
        {
            table.HasCheckConstraint("CK_Transactions_ValidRequiredFields", "[Status] = 'NeedsReview' OR ([Status] = 'Valid' AND [EffectiveDate] IS NOT NULL AND [ChargedAmount] > 0 AND [ChargedCurrency] IS NOT NULL AND [Direction] IS NOT NULL AND [Type] IS NOT NULL)");
            table.HasCheckConstraint("CK_Transactions_OriginalAmountPositive", "[OriginalAmount] IS NULL OR [OriginalAmount] > 0");
        });
        transaction.HasKey(item => item.Id);
        transaction.Property(item => item.ChargedAmount).HasConversion(nullableMoney).HasPrecision(19, 4);
        transaction.Property(item => item.OriginalAmount).HasConversion(nullableMoney).HasPrecision(19, 4);
        transaction.Property(item => item.ChargedCurrency).HasConversion<string>().HasMaxLength(3);
        transaction.Property(item => item.OriginalCurrency).HasConversion<string>().HasMaxLength(3);
        transaction.Property(item => item.Direction).HasConversion<string>().HasMaxLength(10);
        transaction.Property(item => item.Type).HasConversion<string>().HasMaxLength(10);
        transaction.Property(item => item.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        transaction.Property(item => item.Counterparty).HasMaxLength(250);
        transaction.Property(item => item.BankReference).HasMaxLength(500);
        transaction.Property(item => item.Notes).HasMaxLength(1000);
        transaction.Property(item => item.BankTransactionId).HasMaxLength(200);
        transaction.Property(item => item.DuplicateFingerprint).HasMaxLength(64).IsRequired();
        transaction.Property(item => item.RawCsvRow).HasMaxLength(8000);
        transaction.Ignore(item => item.ValidationErrors);
        transaction.HasOne<BankAccount>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
        transaction.HasOne<Category>().WithMany().HasForeignKey(item => item.CategoryId).OnDelete(DeleteBehavior.Restrict);
        transaction.HasOne<ImportBatch>().WithMany().HasForeignKey(item => item.ImportBatchId).OnDelete(DeleteBehavior.Restrict);
        transaction.HasIndex(item => new { item.AccountId, item.FingerprintVersion, item.DuplicateFingerprint }).IsUnique();
        transaction.HasIndex(item => new { item.AccountId, item.BankTransactionId }).IsUnique()
            .HasFilter("[BankTransactionId] IS NOT NULL AND [Status] = 'Valid'");
        transaction.HasIndex(item => new { item.AccountId, item.EffectiveDate, item.Id });
        transaction.Property<byte[]>("Version").IsRowVersion();

        var error = modelBuilder.Entity<TransactionValidationErrorRecord>();
        error.ToTable("TransactionValidationErrors", "cashflow");
        error.HasKey(item => new { item.TransactionId, item.Sequence });
        error.Property(item => item.Message).HasMaxLength(500).IsRequired();
        error.HasOne<Transaction>().WithMany().HasForeignKey(item => item.TransactionId).OnDelete(DeleteBehavior.Cascade);
    }

    /// <summary>Maps transfer pairs with relational uniqueness preventing transaction reuse.</summary>
    private static void configureTransfers(ModelBuilder modelBuilder)
    {
        var transfer = modelBuilder.Entity<InternalTransfer>();
        transfer.ToTable("InternalTransfers", "cashflow");
        transfer.HasKey(item => item.Id);
        transfer.Property(item => item.PreviousOutgoingType).HasConversion<string>().HasMaxLength(10).IsRequired();
        transfer.Property(item => item.PreviousIncomingType).HasConversion<string>().HasMaxLength(10).IsRequired();
        transfer.HasOne<Transaction>().WithMany().HasForeignKey(item => item.OutgoingTransactionId).OnDelete(DeleteBehavior.Restrict);
        transfer.HasOne<Transaction>().WithMany().HasForeignKey(item => item.IncomingTransactionId).OnDelete(DeleteBehavior.Restrict);
        transfer.HasIndex(item => item.OutgoingTransactionId).IsUnique();
        transfer.HasIndex(item => item.IncomingTransactionId).IsUnique();
        transfer.Property<byte[]>("Version").IsRowVersion();
    }

    /// <summary>Maps import lifecycle, attempts, checkpoints, and durable job-submission intent to the Imports-owned schema.</summary>
    private static void configureImports(ModelBuilder modelBuilder)
    {
        var batch = modelBuilder.Entity<ImportBatch>();
        batch.ToTable("ImportBatches", "imports");
        batch.HasKey(item => item.Id);
        batch.Property(item => item.Bank).HasConversion<string>().HasMaxLength(20).IsRequired();
        batch.Property(item => item.OriginalFilename).HasMaxLength(260).IsRequired();
        batch.Property(item => item.StorageReference).HasMaxLength(500).IsRequired();
        batch.Property(item => item.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        batch.Property(item => item.ReconciliationStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        batch.Property(item => item.Outcome).HasMaxLength(1000);
        batch.Ignore(item => item.Attempts);
        batch.HasMany<ImportAttempt>("attempts").WithOne().HasForeignKey(item => item.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        batch.Navigation("attempts").UsePropertyAccessMode(PropertyAccessMode.Field);
        batch.HasOne<BankAccount>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
        batch.Property<byte[]>("Version").IsRowVersion();

        var attempt = modelBuilder.Entity<ImportAttempt>();
        attempt.ToTable("ImportAttempts", "imports");
        attempt.HasKey(item => item.Id);
        attempt.Property(item => item.ErrorSummary).HasMaxLength(500);
        attempt.HasIndex(item => new { item.ImportBatchId, item.AttemptNumber }).IsUnique();

        var checkpoint = modelBuilder.Entity<BalanceCheckpoint>();
        checkpoint.ToTable("BalanceCheckpoints", "imports");
        checkpoint.HasKey(item => item.Id);
        checkpoint.Property(item => item.Balance).HasPrecision(19, 4);
        checkpoint.Property(item => item.Currency).HasConversion<string>().HasMaxLength(3).IsRequired();
        checkpoint.HasOne<ImportBatch>().WithMany().HasForeignKey(item => item.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        checkpoint.HasOne<BankAccount>().WithMany().HasForeignKey(item => item.AccountId).OnDelete(DeleteBehavior.Restrict);
        checkpoint.HasIndex(item => new { item.AccountId, item.Date });

        var outbox = modelBuilder.Entity<ImportJobOutboxRecord>();
        outbox.ToTable("ImportJobOutbox", "imports");
        outbox.HasKey(item => item.Id);
        outbox.HasIndex(item => item.ImportBatchId).IsUnique();
        outbox.HasIndex(item => new { item.DispatchedAtUtc, item.CreatedAtUtc });
        outbox.HasIndex(item => new { item.DispatchedAtUtc, item.ClaimedAtUtc, item.CreatedAtUtc });
        outbox.Property(item => item.LastError).HasMaxLength(500);
        outbox.Property(item => item.BackgroundJobId).HasMaxLength(100);
        outbox.HasOne<ImportBatch>().WithMany().HasForeignKey(item => item.ImportBatchId).OnDelete(DeleteBehavior.Cascade);
        outbox.Property<byte[]>("Version").IsRowVersion();
    }
}
