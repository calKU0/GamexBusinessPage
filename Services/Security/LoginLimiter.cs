using System.Net;
using System.Threading.RateLimiting;

namespace GamexBusinessPage.Services.Security;

/// <summary>
/// Stops password guessing on the admin login. Every attempt is counted before the
/// password is compared, so many requests sent at once cannot slip past the limit.
/// </summary>
public sealed class LoginLimiter : IDisposable
{
    public const int DefaultMaxAttempts = 10;

    public static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    private readonly PartitionedRateLimiter<string> _limiter;

    public LoginLimiter(IConfiguration configuration)
    {
        var maxAttempts = configuration.GetValue("Admin:MaxLoginAttempts", DefaultMaxAttempts);
        _limiter = PartitionedRateLimiter.Create<string, string>(client => RateLimitPartition.GetFixedWindowLimiter(
            client,
            _ => new FixedWindowRateLimiterOptions { PermitLimit = maxAttempts, Window = Window }));
    }

    public bool TryAttempt(IPAddress? address)
    {
        using var lease = _limiter.AttemptAcquire(ClientAddress.LimitKey(address));
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
