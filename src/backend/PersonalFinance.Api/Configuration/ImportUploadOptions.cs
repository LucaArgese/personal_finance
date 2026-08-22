using System.ComponentModel.DataAnnotations;

namespace PersonalFinance.Api.Configuration;

public sealed class ImportUploadOptions
{
    public const string SectionName = "Imports";
    public const long DefaultMaxUploadBytes = 10 * 1024 * 1024;
    public const long MaximumUploadBytes = 100 * 1024 * 1024;

    [Range(1, MaximumUploadBytes)]
    public long MaxUploadBytes { get; init; } = DefaultMaxUploadBytes;
}
