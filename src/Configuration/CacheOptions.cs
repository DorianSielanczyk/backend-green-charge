using System.ComponentModel.DataAnnotations;

namespace GreenCharge.API.Configuration;

public class CacheOptions
{
    public const string SectionName = "Cache";

    [Range(1, 1440)]
    public int ExpirationMinutes { get; init; } = 30;

    [Range(1024, 10 * 1024 * 1024)]
    public long MaximumPayloadBytes { get; init; } = 1024 * 1024;

    public TimeSpan Expiration => TimeSpan.FromMinutes(ExpirationMinutes);
}
