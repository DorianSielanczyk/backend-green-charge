using System.ComponentModel.DataAnnotations;

namespace GreenCharge.API.Configuration;

public class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public RateLimitPolicyOptions Read { get; init; } = new() { PermitLimit = 60 };
    public RateLimitPolicyOptions Write { get; init; } = new() { PermitLimit = 5 };
}

public class RateLimitPolicyOptions
{
    [Range(1, 10_000)]
    public int PermitLimit { get; init; }

    [Range(1, 60)]
    public int WindowMinutes { get; init; } = 1;

    public TimeSpan Window => TimeSpan.FromMinutes(WindowMinutes);
}
