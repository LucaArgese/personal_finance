using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Configuration;

public sealed class HangfireDashboardStorageOptions
{
    public const string SectionName = "ConnectionStrings";

    [Required(AllowEmptyStrings = false)]
    public string PersonalFinance { get; init; } = string.Empty;
}
