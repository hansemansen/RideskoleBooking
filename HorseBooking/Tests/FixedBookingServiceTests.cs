using HorseBooking.Data;
using HorseBooking.Pages;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace HorseBooking.Tests;

public sealed class FixedBookingServiceTests : IAsyncLifetime
{
    private const string InitialIdentityMigration = "20261207010909_InitialSqliteIdentity";
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"horsebooking-tests-{Guid.NewGuid():N}.db");
    private DbContextOptions<ApplicationDbContext> Options =>
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite($"Data Source={_databasePath};Default Timeout=15").Options;

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        foreach (var path in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm", _databasePath + "-journal" })
        {
            if (File.Exists(path)) File.Delete(path);
        }
        return Task.CompletedTask;
    }

    [Fact]
    public async Task ScheduleShowsOnlyTheMatchingWeekdayAndActiveDateRange()
    {
        var (horse, _, rider, _) = await AddPeopleAsync();
        await using (var db = CreateContext())
        {
            var service = new FixedBookingService(db);
            var result = await service.CreateAsync(NewBooking(horse.Id, rider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 1), new(2026, 12, 8)));
            Assert.True(result.Succeeded, result.ErrorMessage);

            var page = new IndexModel(db);
            await page.OnGetAsync(new DateOnly(2026, 12, 1), CancellationToken.None);
            Assert.Equal("Pia", page.RiderAt(horse, 15));

            await page.OnGetAsync(new DateOnly(2026, 12, 2), CancellationToken.None);
            Assert.Null(page.RiderAt(horse, 15));

            await page.OnGetAsync(new DateOnly(2026, 12, 8), CancellationToken.None);
            Assert.Null(page.RiderAt(horse, 15));
        }
    }

    [Fact]
    public async Task EndingBookingKeepsPastDatesAndExcludesTheEndDate()
    {
        var (horse, _, rider, _) = await AddPeopleAsync();
        int bookingId;
        await using (var db = CreateContext())
        {
            var result = await new FixedBookingService(db).CreateAsync(NewBooking(horse.Id, rider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 1)));
            Assert.True(result.Succeeded, result.ErrorMessage);
            bookingId = await db.FixedBookings.Select(item => item.Id).SingleAsync();
        }

        await using (var db = CreateContext())
        {
            var result = await new FixedBookingService(db).EndAsync(bookingId, new(2026, 12, 8));
            Assert.True(result.Succeeded, result.ErrorMessage);
        }

        await using (var db = CreateContext())
        {
            var historical = await db.FixedBookings.SingleAsync();
            Assert.Equal(new DateOnly(2026, 12, 8), historical.EndDate);

            var page = new IndexModel(db);
            await page.OnGetAsync(new DateOnly(2026, 12, 1), CancellationToken.None);
            Assert.Equal("Pia", page.RiderAt(horse, 15));
            await page.OnGetAsync(new DateOnly(2026, 12, 8), CancellationToken.None);
            Assert.Null(page.RiderAt(horse, 15));
        }
    }

    [Fact]
    public async Task RejectsTwoRidersForTheSameHorseAndTime()
    {
        var (horse, _, firstRider, secondRider) = await AddPeopleAsync();
        await using var db = CreateContext();
        var service = new FixedBookingService(db);
        Assert.True((await service.CreateAsync(NewBooking(horse.Id, firstRider.Id, DayOfWeek.Tuesday, 16, new(2026, 12, 1)))).Succeeded);

        var conflict = await service.CreateAsync(NewBooking(horse.Id, secondRider.Id, DayOfWeek.Tuesday, 16, new(2026, 12, 8)));
        Assert.False(conflict.Succeeded);
        Assert.Contains("Hesten", conflict.ErrorMessage);
        Assert.Single(await db.FixedBookings.ToListAsync());
    }

    [Fact]
    public async Task RejectsOneRiderOnTwoHorsesAtTheSameTime()
    {
        var (firstHorse, secondHorse, rider, _) = await AddPeopleAsync();
        await using var db = CreateContext();
        var service = new FixedBookingService(db);
        Assert.True((await service.CreateAsync(NewBooking(firstHorse.Id, rider.Id, DayOfWeek.Wednesday, 17, new(2026, 12, 2)))).Succeeded);

        var conflict = await service.CreateAsync(NewBooking(secondHorse.Id, rider.Id, DayOfWeek.Wednesday, 17, new(2026, 12, 9)));
        Assert.False(conflict.Succeeded);
        Assert.Contains("Rytteren", conflict.ErrorMessage);
        Assert.Single(await db.FixedBookings.ToListAsync());
    }

    [Fact]
    public async Task AllowsReplacementStartingOnTheExclusiveEndDate()
    {
        var (horse, _, firstRider, secondRider) = await AddPeopleAsync();
        await using var db = CreateContext();
        var service = new FixedBookingService(db);
        var first = NewBooking(horse.Id, firstRider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 1), new(2026, 12, 8));
        Assert.True((await service.CreateAsync(first)).Succeeded);

        var next = NewBooking(horse.Id, secondRider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 8));
        var result = await service.CreateAsync(next);
        Assert.True(result.Succeeded, result.ErrorMessage);
        Assert.Equal(2, await db.FixedBookings.CountAsync());
    }

    [Fact]
    public async Task DoesNotTreatCalendarOverlapWithoutASharedWeekdayAsConflict()
    {
        var (horse, _, firstRider, secondRider) = await AddPeopleAsync();
        await using var db = CreateContext();
        var service = new FixedBookingService(db);
        var first = NewBooking(horse.Id, firstRider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 2), new(2026, 12, 6));
        Assert.True((await service.CreateAsync(first)).Succeeded);

        var second = NewBooking(horse.Id, secondRider.Id, DayOfWeek.Tuesday, 15, new(2026, 12, 1), new(2026, 12, 3));
        var result = await service.CreateAsync(second);
        Assert.True(result.Succeeded, result.ErrorMessage);
    }

    [Fact]
    public async Task SQLiteTriggerAlsoRejectsConflictsThatBypassTheService()
    {
        var (horse, _, firstRider, secondRider) = await AddPeopleAsync();
        await using (var db = CreateContext())
        {
            db.FixedBookings.Add(NewBooking(horse.Id, firstRider.Id, DayOfWeek.Thursday, 18, new(2026, 12, 3)));
            await db.SaveChangesAsync();
        }

        await using var secondContext = CreateContext();
        secondContext.FixedBookings.Add(NewBooking(horse.Id, secondRider.Id, DayOfWeek.Thursday, 18, new(2026, 12, 10)));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => secondContext.SaveChangesAsync());
        Assert.Contains("BookingConflict:horse", error.InnerException?.Message);
    }

    [Fact]
    public async Task ConcurrentCreatesCannotPersistDuplicateHorseTime()
    {
        var (horse, _, firstRider, secondRider) = await AddPeopleAsync();
        await using var firstContext = CreateContext();
        await using var secondContext = CreateContext();
        var first = new FixedBookingService(firstContext).CreateAsync(NewBooking(horse.Id, firstRider.Id, DayOfWeek.Friday, 19, new(2026, 12, 4)));
        var second = new FixedBookingService(secondContext).CreateAsync(NewBooking(horse.Id, secondRider.Id, DayOfWeek.Friday, 19, new(2026, 12, 4)));

        var results = await Task.WhenAll(first, second);
        Assert.Single(results.Where(result => result.Succeeded));
        Assert.Single(results.Where(result => !result.Succeeded));
        await using var verify = CreateContext();
        Assert.Single(await verify.FixedBookings.ToListAsync());
    }

    [Fact]
    public async Task BookingDataSurvivesAContextRestartAndPhoneIsStoredAsText()
    {
        var (horse, _, rider, _) = await AddPeopleAsync();
        await using (var db = CreateContext())
        {
            var result = await new FixedBookingService(db).CreateAsync(NewBooking(horse.Id, rider.Id, DayOfWeek.Saturday, 15, new(2026, 12, 5)));
            Assert.True(result.Succeeded, result.ErrorMessage);
        }

        await using var restartedContext = CreateContext();
        await restartedContext.Database.MigrateAsync();
        var savedRider = await restartedContext.Riders.SingleAsync(item => item.PhoneNumber == "0001234567");
        Assert.Equal("0001234567", savedRider.PhoneNumber);
        Assert.Single(await restartedContext.FixedBookings.ToListAsync());
    }

    [Fact]
    public async Task AdditiveMigrationPreservesAnExistingIdentityAccount()
    {
        await using (var db = CreateContext())
        {
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(InitialIdentityMigration);
            db.Users.Add(new IdentityUser { UserName = "preserved-test-user", NormalizedUserName = "PRESERVED-TEST-USER" });
            await db.SaveChangesAsync();
        }

        await using (var db = CreateContext()) await db.Database.MigrateAsync();
        await using var verify = CreateContext();
        Assert.True(await verify.Users.AnyAsync(user => user.UserName == "preserved-test-user"));
        Assert.Empty(await verify.Horses.ToListAsync());
    }

    [Fact]
    public async Task CancellationAndSingleAreIndependentAndOnlyAffectOneOccurrence()
    {
        var (horse, other, pia, noah) = await AddPeopleAsync();
        var date = new DateOnly(2026, 12, 8);
        await using var db = CreateContext();
        var fixedService = new FixedBookingService(db);
        var regular = NewBooking(horse.Id, pia.Id, date.DayOfWeek, 15, date.AddDays(-7));
        Assert.True((await fixedService.CreateAsync(regular)).Succeeded);
        var service = new DayBookingService(db);
        Task<BookingOperationResult> Change(Horse h, string action, int id) =>
            service.ChangeAsync(date, h.Id, 15, action, id);

        Assert.False((await Change(horse, "book", noah.Id)).Succeeded);
        Assert.False((await Change(other, "book", pia.Id)).Succeeded);
        Assert.True((await Change(horse, "cancel", regular.Id)).Succeeded);
        var cancellation = await db.Cancellations.SingleAsync();
        Assert.True((await Change(horse, "book", noah.Id)).Succeeded);
        Assert.False((await Change(horse, "restore", cancellation.Id)).Succeeded);
        Assert.False((await Change(other, "book", noah.Id)).Succeeded);
        Assert.True((await Change(other, "book", pia.Id)).Succeeded);
        await using var reader = CreateContext();
        var page = new IndexModel(reader);
        await page.OnGetAsync(date, default);
        Assert.Equal("Noah", page.RiderAt(horse, 15));
        Assert.Equal("Pia", page.RiderAt(other, 15));
        Assert.Null(page.RiderAt(other, 16));
        foreach (var day in new[] { date.AddDays(-7), date.AddDays(7) })
        {
            await page.OnGetAsync(day, default);
            Assert.Equal("Pia", page.RiderAt(horse, 15));
            Assert.Null(page.RiderAt(other, 15));
        }

        var replacement = await db.SingleBookings.SingleAsync(b => b.HorseId == horse.Id);
        Assert.False((await service.ChangeAsync(date.AddDays(1), horse.Id, 15, "delete", replacement.Id)).Succeeded);
        Assert.True((await Change(horse, "delete", replacement.Id)).Succeeded);
        await page.OnGetAsync(date, default);
        Assert.Null(page.RiderAt(horse, 15));
        Assert.Equal(cancellation.Id, page.SlotAt(horse, 15).CancellationId);
        Assert.Contains("Rytteren", (await Change(horse, "restore", cancellation.Id)).ErrorMessage);
        Assert.True((await Change(other, "delete", (await db.SingleBookings.SingleAsync()).Id)).Succeeded);
        Assert.True((await Change(horse, "restore", cancellation.Id)).Succeeded);
        await page.OnGetAsync(date, default);
        Assert.Equal("Pia", page.RiderAt(horse, 15));
    }

    [Fact]
    public async Task FixedBookingChecksSinglesAndRespectsExclusiveEnd()
    {
        var (horse, other, pia, noah) = await AddPeopleAsync();
        await using var db = CreateContext();
        var date = new DateOnly(2026, 12, 8);
        Assert.True((await new DayBookingService(db).ChangeAsync(date, horse.Id, 16, "book", pia.Id)).Succeeded);
        var service = new FixedBookingService(db);
        Assert.Contains("Hesten", (await service.CreateAsync(NewBooking(horse.Id, noah.Id, date.DayOfWeek, 16, date))).ErrorMessage);
        Assert.Contains("Rytteren", (await service.CreateAsync(NewBooking(other.Id, pia.Id, date.DayOfWeek, 16, date))).ErrorMessage);
        Assert.True((await service.CreateAsync(NewBooking(horse.Id, pia.Id, date.DayOfWeek, 16, date.AddDays(-7), date))).Succeeded);
        Assert.True((await service.CreateAsync(NewBooking(horse.Id, pia.Id, DayOfWeek.Friday, 16, date))).Succeeded);
    }

    [Fact]
    public async Task ConcurrentRestoreAndSingleCannotBothSucceed()
    {
        var (horse, other, pia, _) = await AddPeopleAsync();
        var date = new DateOnly(2026, 12, 8);
        await using var db = CreateContext();
        var regular = NewBooking(horse.Id, pia.Id, date.DayOfWeek, 15, date);
        Assert.True((await new FixedBookingService(db).CreateAsync(regular)).Succeeded);
        Assert.True((await new DayBookingService(db).ChangeAsync(date, horse.Id, 15, "cancel", regular.Id)).Succeeded);
        var id = (await db.Cancellations.SingleAsync()).Id;
        using var start = new Barrier(2);
        Task<BookingOperationResult> Run(int horseId, string operation, int target) => Task.Run(async () =>
        {
            await using var context = CreateContext();
            Assert.True(start.SignalAndWait(TimeSpan.FromSeconds(10)));
            return await new DayBookingService(context).ChangeAsync(date, horseId, 15, operation, target);
        });
        var results = await Task.WhenAll(Run(horse.Id, "restore", id), Run(other.Id, "book", pia.Id));
        Assert.Single(results.Where(r => r.Succeeded));
        Assert.Equal(1, await db.Attending(date).CountAsync() + await db.SingleBookings.CountAsync());
    }

    [Fact]
    public async Task UpgradeKeepsFixedBookingAndEndingPreservesPastChanges()
    {
        await using (var old = CreateContext())
            await old.GetService<IMigrator>().MigrateAsync("20261207230000_AddRidingSchoolEntities");
        var (horse, _, pia, noah) = await AddPeopleAsync();
        var date = new DateOnly(2026, 12, 8);
        var regular = NewBooking(horse.Id, pia.Id, date.DayOfWeek, 15, date.AddDays(-7));
        await using (var old = CreateContext())
        {
            old.FixedBookings.Add(regular);
            await old.SaveChangesAsync();
        }
        await using (var db = CreateContext())
        {
            await db.Database.MigrateAsync();
            var service = new DayBookingService(db);
            Assert.True((await service.ChangeAsync(date, horse.Id, 15, "cancel", regular.Id)).Succeeded);
            Assert.True((await service.ChangeAsync(date, horse.Id, 15, "book", noah.Id)).Succeeded);
            Assert.True((await new FixedBookingService(db).EndAsync(regular.Id, date.AddDays(7))).Succeeded);
        }

        await using var verify = CreateContext();
        var page = new IndexModel(verify);
        await page.OnGetAsync(date.AddDays(-7), default);
        Assert.Equal("Pia", page.RiderAt(horse, 15));
        await page.OnGetAsync(date, default);
        Assert.Equal("Noah", page.RiderAt(horse, 15));
        Assert.True(page.SlotAt(horse, 15).CancellationId > 0);
        await page.OnGetAsync(date.AddDays(7), default);
        Assert.Null(page.RiderAt(horse, 15));
    }

    private ApplicationDbContext CreateContext() => new(Options);

    private async Task<(Horse Horse, Horse SecondHorse, Rider Rider, Rider SecondRider)> AddPeopleAsync()
    {
        await using var db = CreateContext();
        var horse = new Horse { Name = "Stjerne" };
        var secondHorse = new Horse { Name = "Måne" };
        var rider = new Rider { Name = "Pia", PhoneNumber = "0001234567" };
        var secondRider = new Rider { Name = "Noah", PhoneNumber = "0007654321" };
        db.AddRange(horse, secondHorse, rider, secondRider);
        await db.SaveChangesAsync();
        return (horse, secondHorse, rider, secondRider);
    }

    private static FixedBooking NewBooking(int horseId, int riderId, DayOfWeek day, int hour, DateOnly start, DateOnly? end = null) => new()
    {
        HorseId = horseId,
        RiderId = riderId,
        DayOfWeek = day,
        StartHour = hour,
        StartDate = start,
        EndDate = end
    };
}
