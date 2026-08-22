using PersonalFinance.Domain.Cashflow;

namespace PersonalFinance.Infrastructure.Persistence;

internal static class DefaultCategorySeed
{
    private static readonly Guid Income = id(2);
    private static readonly Guid Housing = id(7);
    private static readonly Guid GroceriesAndHousehold = id(11);
    private static readonly Guid Transport = id(14);
    private static readonly Guid Health = id(18);
    private static readonly Guid Family = id(21);
    private static readonly Guid Lifestyle = id(24);
    private static readonly Guid Financial = id(29);

    public static IReadOnlyList<object> Records { get; } =
    [
        record(Category.NotCategorizedId, "Not Categorized", null, true),
        record(Income, "Income", null),
        record(id(3), "Salary", Income),
        record(id(4), "Benefits", Income),
        record(id(5), "Interest", Income),
        record(id(6), "Other Income", Income),
        record(Housing, "Housing", null),
        record(id(8), "Mortgage or Rent", Housing),
        record(id(9), "Utilities", Housing),
        record(id(10), "Home Maintenance", Housing),
        record(GroceriesAndHousehold, "Groceries and Household", null),
        record(id(12), "Groceries", GroceriesAndHousehold),
        record(id(13), "Household Supplies", GroceriesAndHousehold),
        record(Transport, "Transport", null),
        record(id(15), "Public Transport", Transport),
        record(id(16), "Fuel", Transport),
        record(id(17), "Vehicle Costs", Transport),
        record(Health, "Health", null),
        record(id(19), "Healthcare", Health),
        record(id(20), "Insurance", Health),
        record(Family, "Family", null),
        record(id(22), "Childcare", Family),
        record(id(23), "Education", Family),
        record(Lifestyle, "Lifestyle", null),
        record(id(25), "Dining Out", Lifestyle),
        record(id(26), "Entertainment", Lifestyle),
        record(id(27), "Shopping", Lifestyle),
        record(id(28), "Holidays and Travel", Lifestyle),
        record(Financial, "Financial", null),
        record(id(30), "Bank Fees", Financial),
        record(id(31), "Taxes", Financial),
        record(id(32), "Gifts and Donations", null),
        record(id(33), "Other", null)
    ];

    private static object record(Guid id, string name, Guid? parentId, bool isSystem = false) => new
    {
        Id = id,
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ParentId = parentId,
        IsActive = true,
        IsSystem = isSystem
    };

    private static Guid id(int value) => Guid.Parse($"10000000-0000-0000-0000-{value:D12}");
}
