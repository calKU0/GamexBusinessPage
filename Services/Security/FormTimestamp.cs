using Microsoft.AspNetCore.DataProtection;

namespace GamexBusinessPage.Services.Security;

/// <summary>
/// A signed note of when a form was opened. It goes into the page and comes back
/// with the form, which shows how long filling it in took. Scripts need no time,
/// and a script that never opened the page has no note at all.
/// </summary>
public sealed class FormTimestamp
{
    private readonly IDataProtectionProvider _protection;
    private readonly TimeProvider _time;

    public FormTimestamp(IDataProtectionProvider protection, TimeProvider time)
    {
        _protection = protection;
        _time = time;
    }

    /// <param name="purpose">Name of the form. A token of one form does not work in another.</param>
    public string Create(string purpose)
    {
        return _protection.CreateProtector(purpose).Protect(_time.GetUtcNow().ToUnixTimeMilliseconds().ToString());
    }

    /// <summary>Time since the form was opened, or null when the token is missing or forged.</summary>
    public TimeSpan? Age(string purpose, string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return null;
        }

        try
        {
            var openedAt = long.Parse(_protection.CreateProtector(purpose).Unprotect(token));
            return _time.GetUtcNow() - DateTimeOffset.FromUnixTimeMilliseconds(openedAt);
        }
        catch (Exception exception) when (exception is System.Security.Cryptography.CryptographicException or FormatException)
        {
            return null;
        }
    }
}
