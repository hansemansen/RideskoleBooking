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
