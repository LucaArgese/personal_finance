using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Infrastructure.Configuration;

public sealed class CashflowPersistenceOptions
{
    public const string SectionName = "ConnectionStrings";

    [Required(AllowEmptyStrings = false)]
    public string PersonalFinance { get; init; } = string.Empty;
}
