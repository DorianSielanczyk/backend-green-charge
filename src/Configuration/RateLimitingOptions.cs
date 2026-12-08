using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace GreenCharge.API.Configuration;

public class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    [ValidateObjectMembers]
    public RateLimitPolicyOptions Global { get; init; } = new() { PermitLimit = 100 };

    [ValidateObjectMembers]
    public RateLimitPolicyOptions Read { get; init; } = new() { PermitLimit = 60 };

    [ValidateObjectMembers]
    public RateLimitPolicyOptions Write { get; init; } = new() { PermitLimit = 30 };
}

public class RateLimitPolicyOptions
{
    [Range(1, 10_000)]
    public int PermitLimit { get; init; }

    [Range(1, 60)]
    public int WindowMinutes { get; init; } = 1;

    public TimeSpan Window => TimeSpan.FromMinutes(WindowMinutes);
}
