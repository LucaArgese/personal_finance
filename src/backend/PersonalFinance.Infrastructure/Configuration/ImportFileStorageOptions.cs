using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Infrastructure.Configuration;

public sealed class ImportFileStorageOptions
{
    public const string SectionName = "Imports";

    [Required(AllowEmptyStrings = false)]
    public string StorageRoot { get; init; } = string.Empty;
}
