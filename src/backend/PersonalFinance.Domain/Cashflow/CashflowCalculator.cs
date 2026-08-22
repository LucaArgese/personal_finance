namespace PersonalFinance.Domain.Cashflow;

public static class CashflowCalculator
{
    public static decimal BalanceEffect(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (transaction.Status != TransactionStatus.Valid || !transaction.ChargedAmount.HasValue || !transaction.Direction.HasValue)
        {
            return 0;
        }

        return transaction.Direction == TransactionDirection.Incoming
            ? transaction.ChargedAmount.Value.Amount
            : -transaction.ChargedAmount.Value.Amount;
    }

    public static decimal IncomeEffect(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return isReportable(transaction, TransactionType.Income) ? transaction.ChargedAmount!.Value.Amount : 0;
    }

    public static decimal ExpenseEffect(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return isReportable(transaction, TransactionType.Expense) ? transaction.ChargedAmount!.Value.Amount : 0;
    }

    private static bool isReportable(Transaction transaction, TransactionType expectedType) =>
        transaction.Status == TransactionStatus.Valid && transaction.Type == expectedType && transaction.ChargedAmount.HasValue;
}
