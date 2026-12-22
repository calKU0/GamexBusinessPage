using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text.Json;

namespace GamexBusinessPage.Services.Booking;

/// <summary>Everything that reads or changes bookings goes through here.</summary>
public sealed class BookingService
{
    private const string SlotTaken = "Ten termin został właśnie zajęty. Wybierz inny.";
    private const string ChangedMeanwhile = "Ktoś zmienił tę rezerwację w międzyczasie. Otwórz ją ponownie.";

    private readonly GamexDbContext _db;
    private readonly BookingEmails _emails;
    private readonly BookingSettings _settings;
    private readonly PolishClock _clock;

    public BookingService(GamexDbContext db, BookingEmails emails, IOptions<BookingSettings> settings, PolishClock clock)
    {
        _db = db;
        _emails = emails;
        _settings = settings.Value;
        _clock = clock;
    }

    /// <summary>Taken periods of one machine that touch the given range.</summary>
    public async Task<List<BusyPeriod>> GetBusyAsync(int machineId, DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return await _db.Bookings
            .Where(booking => booking.MachineId == machineId
                && booking.Status != BookingStatus.Cancelled
                && booking.StartsAt < to
                && from < booking.EndsAt)
            .OrderBy(booking => booking.StartsAt)
            .Select(booking => new BusyPeriod(booking.StartsAt, booking.EndsAt, booking.Status))
            .ToListAsync(cancellationToken);
    }

    public Task<BookingEntity?> FindByTokenAsync(string token)
    {
        return _db.Bookings.AsNoTracking().Include(booking => booking.Machine).FirstOrDefaultAsync(booking => booking.Token == token);
    }

    public Task<BookingEntity?> FindAsync(int id)
    {
        return _db.Bookings.AsNoTracking().Include(booking => booking.Machine).FirstOrDefaultAsync(booking => booking.Id == id);
    }

    /// <summary>A booking sent from the public site.</summary>
    public async Task<BookingResult> CreateAsync(CreateBookingRequest request)
    {
        var errors = Validate(request, byOffice: false);
        if (errors.Count > 0)
        {
            return BookingResult.Invalid(errors);
        }

        return await InMachineLockAsync(request.MachineId!.Value, async () =>
        {
            if (await IsTakenAsync(request, exceptId: null))
            {
                return BookingResult.Conflict(SlotTaken);
            }

            // The machine lock does not hold up requests for other machines, so without
            // this one several sent at once would all see the same count. Always taken
            // second, and only here, so it cannot deadlock.
            var emailLock = "booking-email:" + request.Email.ToLowerInvariant();
            await _db.Database.ExecuteSqlAsync($"EXEC sp_getapplock @Resource = {emailLock}, @LockMode = 'Exclusive', @LockOwner = 'Transaction'");

            var pending = await _db.Bookings.CountAsync(other => other.Email == request.Email
                && other.Status == BookingStatus.Pending
                && other.EndsAt > _clock.Now);
            if (pending >= _settings.MaxPendingPerEmail)
            {
                return BookingResult.Invalid("email", $"Masz już {pending} rezerwacji czekających na potwierdzenie. Zadzwoń, a ustalimy resztę: 601 450 146.");
            }

            var booking = await AddAsync(request, BookingStatus.Pending, adminNote: null);
            _db.OutboxEmails.AddRange(_emails.Received(booking), _emails.OfficeNew(booking));
            await _db.SaveChangesAsync();
            return BookingResult.Ok(booking);
        });
    }

    /// <summary>A booking entered by the office, e.g. taken by phone.</summary>
    public async Task<BookingResult> CreateByOfficeAsync(SaveBookingRequest request)
    {
        var errors = Validate(request, byOffice: true);
        if (errors.Count > 0)
        {
            return BookingResult.Invalid(errors);
        }

        return await InMachineLockAsync(request.MachineId!.Value, async () =>
        {
            if (request.Status != BookingStatus.Cancelled && await IsTakenAsync(request, exceptId: null))
            {
                return BookingResult.Conflict(SlotTaken);
            }

            var booking = await AddAsync(request, request.Status, request.AdminNote);
            if (AnnouncementFor(booking) is { } email)
            {
                _db.OutboxEmails.Add(email);
                await _db.SaveChangesAsync();
            }

            return BookingResult.Ok(booking);
        });
    }

    /// <summary>Saves the admin form. The customer hears about it only when it concerns them.</summary>
    public async Task<BookingResult> UpdateAsync(int id, SaveBookingRequest request)
    {
        var errors = Validate(request, byOffice: true);
        if (errors.Count > 0)
        {
            return BookingResult.Invalid(errors);
        }

        // An archived machine cannot be booked again, but bookings it already has
        // must stay editable.
        return await InMachineLockAsync(request.MachineId!.Value, async () =>
        {
            var booking = await _db.Bookings.Include(row => row.Machine).FirstOrDefaultAsync(row => row.Id == id);
            if (booking is null)
            {
                return BookingResult.NotFound();
            }

            if (request.Version is null || !request.Version.SequenceEqual(booking.RowVersion))
            {
                return BookingResult.Conflict(ChangedMeanwhile);
            }

            if (request.Status != BookingStatus.Cancelled && await IsTakenAsync(request, exceptId: id))
            {
                return BookingResult.Conflict(SlotTaken);
            }

            var previousStatus = booking.Status;
            var hasNewEmail = !string.Equals(booking.Email, request.Email, StringComparison.OrdinalIgnoreCase);
            var isMoved = booking.StartsAt != request.StartsAt
                || booking.EndsAt != request.EndsAt
                || booking.MachineId != request.MachineId
                || booking.SiteAddress != request.SiteAddress;

            Apply(booking, request);
            booking.Machine = await _db.Machines.FindAsync(booking.MachineId);
            booking.Status = request.Status;
            booking.AdminNote = Clean(request.AdminNote);
            booking.UpdatedAt = _clock.Now;
            if (isMoved)
            {
                booking.ReminderQueuedAt = null;
            }

            // A corrected address has received nothing yet, not even the link.
            var email = booking.Status != previousStatus || hasNewEmail ? AnnouncementFor(booking)
                : isMoved && booking.Status != BookingStatus.Cancelled && booking.EndsAt > _clock.Now ? _emails.Changed(booking)
                : null;
            if (email is not null)
            {
                _db.OutboxEmails.Add(email);
            }

            await _db.SaveChangesAsync();
            return BookingResult.Ok(booking);
        }, allowArchived: true);
    }

    /// <summary>Accepts a pending booking. Its slot is already held, so nothing can collide.</summary>
    public Task<BookingResult> ConfirmAsync(int id)
    {
        return ChangeStatusAsync(row => row.Id == id, booking =>
        {
            if (booking.Status == BookingStatus.Cancelled)
            {
                return BookingResult.Conflict("Ta rezerwacja jest anulowana. Otwórz ją i zmień status, żeby ją przywrócić.");
            }

            if (booking.Status == BookingStatus.Pending)
            {
                booking.Status = BookingStatus.Confirmed;
                _db.OutboxEmails.Add(_emails.Confirmed(booking));
            }

            return BookingResult.Ok(booking);
        });
    }

    public Task<BookingResult> CancelByOfficeAsync(int id)
    {
        return ChangeStatusAsync(row => row.Id == id, booking =>
        {
            if (booking.Status != BookingStatus.Cancelled)
            {
                booking.Status = BookingStatus.Cancelled;
                _db.OutboxEmails.Add(_emails.Cancelled(booking));
            }

            return BookingResult.Ok(booking);
        });
    }

    public Task<BookingResult> CancelByCustomerAsync(string token)
    {
        return ChangeStatusAsync(row => row.Token == token, booking =>
        {
            if (!CanCustomerCancel(booking))
            {
                return BookingResult.Conflict("Tej rezerwacji nie można już anulować przez stronę. Zadzwoń: 601 450 146.");
            }

            booking.Status = BookingStatus.Cancelled;
            _db.OutboxEmails.AddRange(_emails.Cancelled(booking), _emails.OfficeCancelled(booking));
            return BookingResult.Ok(booking);
        });
    }

    public bool CanCustomerCancel(BookingEntity booking)
    {
        return booking.Status != BookingStatus.Cancelled && booking.StartsAt > _clock.Now;
    }

    public async Task<BookingPage> SearchAsync(BookingQuery query, CancellationToken cancellationToken = default)
    {
        var bookings = _db.Bookings.AsNoTracking();

        if (query.Status is { } status)
        {
            bookings = bookings.Where(booking => booking.Status == status);
        }

        if (query.MachineId is { } machineId)
        {
            bookings = bookings.Where(booking => booking.MachineId == machineId);
        }

        if (query.From is { } from)
        {
            bookings = bookings.Where(booking => booking.EndsAt > from);
        }

        if (query.To is { } to)
        {
            bookings = bookings.Where(booking => booking.StartsAt < to);
        }

        foreach (var word in (query.Search ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(5))
        {
            // "GX-2026-0012" is not stored; the number at its end is the key.
            var number = int.TryParse(word.Split('-')[^1], out var parsed) && word.StartsWith("GX-", StringComparison.OrdinalIgnoreCase) ? parsed : -1;
            bookings = bookings.Where(booking => booking.Id == number
                || booking.FirstName.Contains(word)
                || booking.LastName.Contains(word)
                || booking.Email.Contains(word)
                || booking.Phone.Contains(word)
                || booking.SiteAddress.Contains(word));
        }

        var total = await bookings.CountAsync(cancellationToken);
        var pageSize = Math.Clamp(query.PageSize ?? BookingQuery.DefaultPageSize, 1, BookingQuery.MaxPageSize);
        var page = Math.Clamp(query.Page ?? 1, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));

        var rows = await Sort(bookings, query.Sort, query.Desc ?? false)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Include(booking => booking.Machine)
            .ToListAsync(cancellationToken);

        return new BookingPage(rows.Select(BookingRow.From).ToList(), total, page, pageSize);
    }

    public async Task<BookingStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var now = _clock.Now;
        var weekAhead = now.AddDays(7);
        var monthStart = new DateTime(now.Year, now.Month, 1);
        var nextMonth = monthStart.AddMonths(1);

        var pending = await _db.Bookings.CountAsync(booking => booking.Status == BookingStatus.Pending && booking.EndsAt > now, cancellationToken);
        var upcoming = await _db.Bookings.CountAsync(booking => booking.Status == BookingStatus.Confirmed && booking.StartsAt >= now && booking.StartsAt < weekAhead, cancellationToken);
        var month = _db.Bookings.Where(booking => booking.StartsAt >= monthStart && booking.StartsAt < nextMonth);
        var active = await month.CountAsync(booking => booking.Status != BookingStatus.Cancelled, cancellationToken);
        var cancelled = await month.CountAsync(booking => booking.Status == BookingStatus.Cancelled, cancellationToken);

        var usage = await _db.Bookings
            .Where(booking => booking.Status != BookingStatus.Cancelled)
            .GroupBy(booking => booking.MachineId)
            .Select(group => new { MachineId = group.Key, Bookings = group.Count() })
            .OrderByDescending(group => group.Bookings)
            .ThenBy(group => group.MachineId)
            .Take(3)
            .ToListAsync(cancellationToken);
        var usedIds = usage.Select(item => item.MachineId).ToList();
        var machines = await _db.Machines.AsNoTracking().Where(machine => usedIds.Contains(machine.Id)).ToDictionaryAsync(machine => machine.Id, cancellationToken);

        return new BookingStatistics(
            pending,
            upcoming,
            active,
            cancelled,
            usage.Select(item => new MachineUsage(machines[item.MachineId].DisplayName, item.Bookings)).ToList());
    }

    /// <summary>
    /// Messages that could not be delivered so far. One without an error is included
    /// once its attempts ran out: the site stopped during the last of them.
    /// </summary>
    public Task<List<FailedMail>> GetFailedMailsAsync(CancellationToken cancellationToken = default)
    {
        return FailedMails()
            .OrderBy(email => email.Id)
            .Take(50)
            .Select(email => new FailedMail(
                email.Id,
                email.ToAddress,
                email.Subject,
                email.LastError,
                email.Attempts < BookingMailWorker.MaxAttempts ? email.NextAttemptAt : null))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Puts a failed message back at the start of its attempts. False when it is not waiting any more.</summary>
    public async Task<bool> RetryMailAsync(int id)
    {
        var now = _clock.Now;
        return await FailedMails()
            .Where(email => email.Id == id)
            .ExecuteUpdateAsync(email => email
                .SetProperty(row => row.Attempts, 0)
                .SetProperty(row => row.LastError, (string?)null)
                .SetProperty(row => row.NextAttemptAt, now)) > 0;
    }

    private IQueryable<OutboxEmailEntity> FailedMails()
    {
        var now = _clock.Now;
        return _db.OutboxEmails.Where(email => email.SentAt == null
            && (email.LastError != null || (email.Attempts >= BookingMailWorker.MaxAttempts && email.NextAttemptAt <= now)));
    }

    private static IQueryable<BookingEntity> Sort(IQueryable<BookingEntity> bookings, string? sort, bool descending)
    {
        var ordered = sort switch
        {
            "created" => descending ? bookings.OrderByDescending(booking => booking.CreatedAt) : bookings.OrderBy(booking => booking.CreatedAt),
            "status" => descending ? bookings.OrderByDescending(booking => booking.Status) : bookings.OrderBy(booking => booking.Status),
            "machine" => descending
                ? bookings.OrderByDescending(booking => booking.Machine!.Brand).ThenByDescending(booking => booking.Machine!.Model)
                : bookings.OrderBy(booking => booking.Machine!.Brand).ThenBy(booking => booking.Machine!.Model),
            "customer" => descending
                ? bookings.OrderByDescending(booking => booking.LastName).ThenByDescending(booking => booking.FirstName)
                : bookings.OrderBy(booking => booking.LastName).ThenBy(booking => booking.FirstName),
            _ => descending ? bookings.OrderByDescending(booking => booking.StartsAt) : bookings.OrderBy(booking => booking.StartsAt)
        };

        // Without a unique last key, rows that tie could repeat or go missing
        // between pages.
        return ordered.ThenBy(booking => booking.Id);
    }

    /// <summary>
    /// Runs the check and the write as one unit per machine. Two customers sending the
    /// same slot at once would both pass the availability check; the lock on the
    /// machine's row makes the second one wait and then see the first booking.
    /// Bookings of other machines are not held up.
    /// </summary>
    private async Task<BookingResult> InMachineLockAsync(
        int machineId, Func<Task<BookingResult>> action, bool allowArchived = false)
    {
        return await InTransactionAsync(async () =>
        {
            var found = await _db.Database
                .SqlQuery<bool>($"""
                          SELECT IsArchived AS Value FROM Machines WITH (UPDLOCK, HOLDLOCK)
                          WHERE Id = {machineId}
                          """)
                .ToListAsync();

            return found.Count == 0 || (found[0] && !allowArchived)
                ? BookingResult.Invalid("machineId", "Tej maszyny nie można już zarezerwować.")
                : await action();
        });
    }

    private Task<BookingResult> ChangeStatusAsync(
        System.Linq.Expressions.Expression<Func<BookingEntity, bool>> which,
        Func<BookingEntity, BookingResult> change)
    {
        return InTransactionAsync(async () =>
        {
            var booking = await _db.Bookings.Include(row => row.Machine).FirstOrDefaultAsync(which);
            if (booking is null)
            {
                return BookingResult.NotFound();
            }

            var result = change(booking);
            if (result.Outcome == BookingOutcome.Ok && _db.ChangeTracker.HasChanges())
            {
                booking.UpdatedAt = _clock.Now;
                await _db.SaveChangesAsync();
            }

            return result;
        });
    }

    private async Task<BookingResult> InTransactionAsync(Func<Task<BookingResult>> action)
    {
        try
        {
            return await _db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                // A retry must not carry over what the failed attempt had tracked.
                _db.ChangeTracker.Clear();
                await using var transaction = await _db.Database.BeginTransactionAsync();
                var result = await action();
                if (result.Outcome == BookingOutcome.Ok)
                {
                    await transaction.CommitAsync();
                }

                return result;
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            return BookingResult.Conflict(ChangedMeanwhile);
        }
    }

    private Task<bool> IsTakenAsync(BookingDetails request, int? exceptId)
    {
        return _db.Bookings.AnyAsync(other => other.MachineId == request.MachineId
            && other.Id != exceptId
            && other.Status != BookingStatus.Cancelled
            && other.StartsAt < request.EndsAt
            && request.StartsAt < other.EndsAt);
    }

    private async Task<BookingEntity> AddAsync(BookingDetails request, BookingStatus status, string? adminNote)
    {
        var now = _clock.Now;
        var booking = new BookingEntity
        {
            Token = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24)),
            Status = status,
            AdminNote = Clean(adminNote),
            CreatedAt = now,
            UpdatedAt = now
        };
        Apply(booking, request);
        booking.Machine = await _db.Machines.FindAsync(booking.MachineId);
        _db.Bookings.Add(booking);

        // Saved before the e-mails are written, because they quote the number.
        await _db.SaveChangesAsync();
        return booking;
    }

    /// <summary>
    /// The e-mail that tells the customer about the booking's current status, or null
    /// when the term has passed: the office tidying up old entries is not news.
    /// </summary>
    private OutboxEmailEntity? AnnouncementFor(BookingEntity booking) => booking.Status switch
    {
        _ when booking.EndsAt <= _clock.Now => null,
        BookingStatus.Confirmed => _emails.Confirmed(booking),
        BookingStatus.Cancelled => _emails.Cancelled(booking),
        _ => _emails.Received(booking)
    };

    private static void Apply(BookingEntity booking, BookingDetails request)
    {
        booking.MachineId = request.MachineId!.Value;
        booking.StartsAt = request.StartsAt!.Value;
        booking.EndsAt = request.EndsAt!.Value;
        booking.FirstName = request.FirstName;
        booking.LastName = request.LastName;
        booking.Email = request.Email;
        booking.Phone = request.Phone;
        booking.SiteAddress = request.SiteAddress;
        booking.CustomerNote = Clean(request.CustomerNote);
    }

    /// <summary>Tidies the input, then collects every problem at once, keyed by JSON field name.</summary>
    private Dictionary<string, string> Validate(BookingDetails request, bool byOffice)
    {
        request.FirstName = request.FirstName?.Trim() ?? string.Empty;
        request.LastName = request.LastName?.Trim() ?? string.Empty;
        request.Email = request.Email?.Trim() ?? string.Empty;
        request.Phone = request.Phone?.Trim() ?? string.Empty;
        request.SiteAddress = request.SiteAddress?.Trim() ?? string.Empty;
        request.StartsAt = request.StartsAt is { } start ? PolishClock.Normalize(start) : null;
        request.EndsAt = request.EndsAt is { } end ? PolishClock.Normalize(end) : null;

        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true);

        var errors = new Dictionary<string, string>();
        foreach (var result in results)
        {
            errors.TryAdd(JsonNamingPolicy.CamelCase.ConvertName(result.MemberNames.First()), result.ErrorMessage!);
        }

        // The pattern on the property is loose; this is the parser the mail is sent with.
        if (!errors.ContainsKey("email") && !MailAddress.TryCreate(request.Email, out _))
        {
            errors["email"] = "Podaj poprawny adres e-mail.";
        }

        if (request is SaveBookingRequest save && !Enum.IsDefined(save.Status))
        {
            errors["status"] = "Nieznany status.";
        }

        if (request.StartsAt is { } startsAt && request.EndsAt is { } endsAt)
        {
            foreach (var (field, message) in BookingRules.Validate(startsAt, endsAt, _clock.Now, byOffice))
            {
                errors.TryAdd(field, message);
            }
        }

        return errors;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
