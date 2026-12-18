using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using static HorseBooking.Data.BookingOperationResult;

namespace HorseBooking.Data;

public static class ScheduleQueries
{
    public static IQueryable<FixedBooking> OnDate(this ApplicationDbContext db, DateOnly date) =>
        db.FixedBookings.AsNoTracking().Where(b => b.DayOfWeek == date.DayOfWeek
            && b.StartDate <= date && (b.EndDate == null || date < b.EndDate));

    public static IQueryable<FixedBooking> Attending(this ApplicationDbContext db, DateOnly date) =>
        db.OnDate(date).Where(b => !db.Cancellations.Any(c => c.FixedBookingId == b.Id && c.Date == date));
}

public sealed class DayBookingService(ApplicationDbContext db)
{
    public async Task<BookingOperationResult> ChangeAsync(DateOnly date, int horseId, int hour,
        string operation, int targetId, CancellationToken ct = default)
    {
        if (hour is < 15 or > 19 || date == default || targetId <= 0)
            return Failure("Vælg en gyldig tid og rytter.");

        const string changed = "Tiden er ændret. Kontrollér skemaet og prøv igen.";
        try
        {
            // SQLite tager skrivelåsen før første læsning, også ved ændringer af faste tider.
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            var fixedSlot = db.OnDate(date).Where(b => b.HorseId == horseId && b.StartHour == hour);

            switch (operation)
            {
                case "cancel":
                    if (!await fixedSlot.AnyAsync(b => b.Id == targetId, ct)
                        || await db.Cancellations.AnyAsync(c => c.FixedBookingId == targetId && c.Date == date, ct))
                        return Failure(changed);
                    db.Cancellations.Add(new Cancellation { FixedBookingId = targetId, Date = date });
                    break;

                case "restore":
                    var cancellation = await db.Cancellations.SingleOrDefaultAsync(c =>
                        c.Id == targetId && c.Date == date, ct);
                    if (cancellation is null) return Failure(changed);
                    var original = await fixedSlot.SingleOrDefaultAsync(b => b.Id == cancellation.FixedBookingId, ct);
                    if (original is null) return Failure(changed);
                    var restoreConflict = await ConflictAsync(date, horseId, hour, original.RiderId, ct);
                    if (restoreConflict != null) return Failure(restoreConflict);
                    db.Cancellations.Remove(cancellation);
                    break;

                case "book":
                    if (!await db.Horses.AnyAsync(h => h.Id == horseId, ct)
                        || !await db.Riders.AnyAsync(r => r.Id == targetId, ct))
                        return Failure("Vælg en eksisterende hest og rytter.");
                    var conflict = await ConflictAsync(date, horseId, hour, targetId, ct);
                    if (conflict != null) return Failure(conflict);
                    db.SingleBookings.Add(new SingleBooking
                        { HorseId = horseId, RiderId = targetId, Date = date, StartHour = hour });
                    break;

                case "delete":
                    var single = await db.SingleBookings.SingleOrDefaultAsync(b => b.Id == targetId
                        && b.Date == date && b.HorseId == horseId && b.StartHour == hour, ct);
                    if (single is null) return Failure(changed);
                    db.SingleBookings.Remove(single);
                    break;

                default:
                    return Failure("Ukendt handling.");
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return Success();
        }
        catch (SqliteException e) when (e.SqliteErrorCode is 5 or 6)
        {
            return Failure("Databasen er optaget. Prøv igen om lidt.");
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException { SqliteErrorCode: 19 })
        {
            db.ChangeTracker.Clear();
            return Failure(changed);
        }
    }

    private async Task<string?> ConflictAsync(DateOnly date, int horseId, int hour, int riderId, CancellationToken ct)
    {
        var occupied = db.Attending(date).Where(b => b.StartHour == hour)
            .Select(b => new { b.HorseId, b.RiderId })
            .Concat(db.SingleBookings.Where(b => b.Date == date && b.StartHour == hour)
                .Select(b => new { b.HorseId, b.RiderId }));

        if (await occupied.AnyAsync(b => b.HorseId == horseId, ct))
            return "Hesten er allerede booket på dette tidspunkt.";
        if (await occupied.AnyAsync(b => b.RiderId == riderId, ct))
            return "Rytteren er allerede booket på en anden hest på dette tidspunkt.";
        return null;
    }
}
