using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using GamexBusinessPage.Models.Contact;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
using System.Text;

namespace GamexBusinessPage.Services.Booking;

/// <summary>
/// Sends what waits in OutboxEmails and queues reminders. Working in the background
/// keeps the booking request fast, and a mail server that is down only delays the
/// message: it is tried again, also after the site restarts.
/// </summary>
public sealed class BookingMailWorker : BackgroundService
{
    /// <summary>With the growing pauses between them, these attempts span about a day and a half.</summary>
    public const int MaxAttempts = 11;

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(10);

    // How long a message stays claimed. If the site dies while sending, it becomes
    // available again after this time.
    private static readonly TimeSpan ClaimTime = TimeSpan.FromMinutes(5);

    private readonly IServiceScopeFactory _scopes;
    private readonly BookingSettings _settings;
    private readonly SmtpSettings _smtp;
    private readonly PolishClock _clock;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<BookingMailWorker> _logger;

    public BookingMailWorker(
        IServiceScopeFactory scopes,
        IOptions<BookingSettings> settings,
        IOptions<SmtpSettings> smtp,
        PolishClock clock,
        IWebHostEnvironment environment,
        ILogger<BookingMailWorker> logger)
    {
        _scopes = scopes;
        _settings = settings.Value;
        _smtp = smtp.Value;
        _clock = clock;
        _environment = environment;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        try
        {
            do
            {
                try
                {
                    await QueueRemindersAsync(stoppingToken);
                    await SendWaitingAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // An exception that escapes would stop the whole site.
                    _logger.LogError(ex, "Processing booking e-mails failed. Trying again in {Interval}.", PollInterval);
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // The site is shutting down.
        }
    }

    public async Task QueueRemindersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GamexDbContext>();
        var emails = scope.ServiceProvider.GetRequiredService<BookingEmails>();
        var now = _clock.Now;
        var limit = now.AddHours(_settings.ReminderHoursBefore);

        var due = await db.Bookings
            .Include(booking => booking.Machine)
            .Where(booking => booking.Status == BookingStatus.Confirmed
                && booking.ReminderQueuedAt == null
                && booking.StartsAt > now
                && booking.StartsAt <= limit)
            .Take(50)
            .ToListAsync(cancellationToken);

        foreach (var booking in due)
        {
            booking.ReminderQueuedAt = now;
            db.OutboxEmails.Add(emails.Reminder(booking));

            try
            {
                // Mark and message are saved together. The row version turns away a
                // second instance of the site that picked up the same booking.
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                db.ChangeTracker.Clear();
                return;
            }
        }
    }

    public async Task SendWaitingAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<GamexDbContext>();
        var now = _clock.Now;

        var waiting = await db.OutboxEmails
            .AsNoTracking()
            .Where(email => email.SentAt == null && email.NextAttemptAt <= now && email.Attempts < MaxAttempts)
            .OrderBy(email => email.Id)
            .Take(20)
            .ToListAsync(cancellationToken);

        foreach (var email in waiting)
        {
            // Claim it with a conditional update: IIS briefly runs two copies of the
            // site during a recycle, and only one of them may send the message.
            var claimed = await db.OutboxEmails
                .Where(row => row.Id == email.Id && row.SentAt == null && row.Attempts == email.Attempts)
                .ExecuteUpdateAsync(
                    row => row
                        .SetProperty(item => item.Attempts, item => item.Attempts + 1)
                        .SetProperty(item => item.LastError, (string?)null)
                        .SetProperty(item => item.NextAttemptAt, _clock.Now.Add(ClaimTime)),
                    cancellationToken);
            if (claimed == 0)
            {
                continue;
            }

            await SendClaimedAsync(db, email, cancellationToken);
        }
    }

    private async Task SendClaimedAsync(GamexDbContext db, OutboxEmailEntity email, CancellationToken cancellationToken)
    {
        var row = db.OutboxEmails.Where(item => item.Id == email.Id);

        try
        {
            await DeliverAsync(email, cancellationToken);

            // Not cancellable: the message is out, and forgetting that would send it twice.
            await row.ExecuteUpdateAsync(
                item => item.SetProperty(sent => sent.SentAt, _clock.Now).SetProperty(sent => sent.LastError, (string?)null),
                CancellationToken.None);
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException or FormatException or IOException or UnauthorizedAccessException)
        {
            // 2, 4, 8... minutes, so an outage is neither hammered nor given up on early.
            var retryAt = _clock.Now.AddMinutes(Math.Pow(2, email.Attempts + 1));
            var error = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            await row.ExecuteUpdateAsync(
                item => item.SetProperty(failed => failed.NextAttemptAt, retryAt).SetProperty(failed => failed.LastError, error),
                CancellationToken.None);
            _logger.LogWarning(ex, "Booking e-mail {EmailId} was not sent (attempt {Attempt} of {Max}).", email.Id, email.Attempts + 1, MaxAttempts);
        }
    }

    private async Task DeliverAsync(OutboxEmailEntity email, CancellationToken cancellationToken)
    {
        using var client = CreateClient();
        using var message = new MailMessage
        {
            From = new MailAddress(_smtp.FromAddress, "GAMEX Olkusz", Encoding.UTF8),
            Subject = email.Subject,
            SubjectEncoding = Encoding.UTF8,
            HeadersEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(email.TextBody, Encoding.UTF8, "text/plain"));
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(email.HtmlBody, Encoding.UTF8, "text/html"));
        message.To.Add(new MailAddress(email.ToAddress, email.ToName, Encoding.UTF8));
        if (!string.IsNullOrWhiteSpace(email.ReplyTo))
        {
            message.ReplyToList.Add(email.ReplyTo);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_smtp.TimeoutSeconds));
        try
        {
            await client.SendMailAsync(message, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // An ordinary failure: tried again later, and the next message gets its turn.
            throw new SmtpException($"The mail server did not answer within {_smtp.TimeoutSeconds} s.");
        }
    }

    private SmtpClient CreateClient()
    {
        if (string.IsNullOrWhiteSpace(_smtp.FromAddress))
        {
            throw new InvalidOperationException("Smtp:FromAddress is not configured.");
        }

        if (!string.IsNullOrWhiteSpace(_settings.MailPickupDirectory))
        {
            var directory = Path.GetFullPath(_settings.MailPickupDirectory, _environment.ContentRootPath);
            Directory.CreateDirectory(directory);
            return new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = directory };
        }

        if (string.IsNullOrWhiteSpace(_smtp.Host))
        {
            throw new InvalidOperationException("Smtp:Host is not configured.");
        }

        var client = new SmtpClient(_smtp.Host, _smtp.Port)
        {
            EnableSsl = _smtp.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };
        if (!string.IsNullOrWhiteSpace(_smtp.UserName))
        {
            client.Credentials = new NetworkCredential(_smtp.UserName, _smtp.Password);
        }

        return client;
    }
}
