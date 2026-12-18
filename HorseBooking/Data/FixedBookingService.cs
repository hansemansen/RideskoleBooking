using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Data;

public sealed record BookingOperationResult(bool Succeeded, string? ErrorMessage = null)
{
    public static BookingOperationResult Success() => new(true);
    public static BookingOperationResult Failure(string message) => new(false, message);
}

public sealed class FixedBookingService(ApplicationDbContext db)
{
    public async Task<BookingOperationResult> CreateAsync(FixedBooking booking, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(booking.DayOfWeek))
            return BookingOperationResult.Failure("Vælg en gyldig ugedag.");
        if (booking.StartHour is < 15 or > 19)
            return BookingOperationResult.Failure("Vælg en starttid mellem kl. 15 og 19.");
        if (booking.EndDate is not null && booking.EndDate <= booking.StartDate)
            return BookingOperationResult.Failure("Slutdatoen skal ligge efter startdatoen.");

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var candidates = await db.FixedBookings
                .Where(existing => existing.DayOfWeek == booking.DayOfWeek
                    && existing.StartHour == booking.StartHour
                    && (existing.HorseId == booking.HorseId || existing.RiderId == booking.RiderId))
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            foreach (var existing in candidates)
            {
                if (!PeriodsOverlapOnWeekday(existing, booking)) continue;

                if (existing.HorseId == booking.HorseId)
                    return BookingOperationResult.Failure(HorseConflictMessage);

                return BookingOperationResult.Failure(RiderConflictMessage);
            }

            var single = await db.SingleBookings.AsNoTracking()
                .Where(b => b.StartHour == booking.StartHour && b.Date.DayOfWeek == booking.DayOfWeek
                    && b.Date >= booking.StartDate && (booking.EndDate == null || b.Date < booking.EndDate)
                    && (b.HorseId == booking.HorseId || b.RiderId == booking.RiderId))
                .OrderBy(b => b.Date).FirstOrDefaultAsync(cancellationToken);
            if (single != null)
            {
                var who = single.HorseId == booking.HorseId ? "Hesten" : "Rytteren";
                return BookingOperationResult.Failure($"{who} har en enkelttime den {single.Date:dd-MM-yyyy} kl. {single.StartHour}.");
            }

            db.FixedBookings.Add(booking);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return BookingOperationResult.Success();
        }
        catch (DbUpdateException exception) when (TryGetConflict(exception, out var message))
        {
            db.Entry(booking).State = EntityState.Detached;
            return BookingOperationResult.Failure(message);
        }
        catch (SqliteException exception) when (exception.SqliteErrorCode is 5 or 6)
        {
            db.Entry(booking).State = EntityState.Detached;
            return BookingOperationResult.Failure("Bookingen kolliderede med en samtidig ændring. Genindlæs siden, og prøv igen.");
        }
    }

    public async Task<BookingOperationResult> EndAsync(int bookingId, DateOnly endDate, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var booking = await db.FixedBookings.SingleOrDefaultAsync(item => item.Id == bookingId, cancellationToken);
        if (booking is null)
            return BookingOperationResult.Failure("Bookingen blev ikke fundet.");
        if (booking.EndDate is not null)
            return BookingOperationResult.Failure("Bookingen er allerede afsluttet.");
        if (endDate <= booking.StartDate)
            return BookingOperationResult.Failure("Slutdatoen skal ligge efter startdatoen.");

        booking.EndDate = endDate;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return BookingOperationResult.Success();
    }

    public static bool PeriodsOverlapOnWeekday(FixedBooking first, FixedBooking second)
    {
        if (first.DayOfWeek != second.DayOfWeek) return false;

        var laterStart = first.StartDate >= second.StartDate ? first.StartDate : second.StartDate;
        var nextSharedOccurrence = NextOccurrenceOnOrAfter(laterStart, first.DayOfWeek);

        return (first.EndDate is null || nextSharedOccurrence < first.EndDate.Value)
            && (second.EndDate is null || nextSharedOccurrence < second.EndDate.Value);
    }

    private static DateOnly NextOccurrenceOnOrAfter(DateOnly date, DayOfWeek dayOfWeek)
    {
        var daysUntil = ((int)dayOfWeek - (int)date.DayOfWeek + 7) % 7;
        return date.AddDays(daysUntil);
    }

    private static bool TryGetConflict(DbUpdateException exception, out string message)
    {
        var sqlite = exception.InnerException as SqliteException;
        if (sqlite?.SqliteErrorCode == 19 && sqlite.Message.Contains("BookingConflict:horse", StringComparison.Ordinal))
        {
            message = HorseConflictMessage;
            return true;
        }

        if (sqlite?.SqliteErrorCode == 19 && sqlite.Message.Contains("BookingConflict:rider", StringComparison.Ordinal))
        {
            message = RiderConflictMessage;
            return true;
        }

        message = string.Empty;
        return false;
    }

    private const string HorseConflictMessage = "Hesten er allerede fastbooket på dette tidspunkt i en overlappende periode.";
    private const string RiderConflictMessage = "Rytteren er allerede fastbooket på en anden hest på dette tidspunkt i en overlappende periode.";
}
