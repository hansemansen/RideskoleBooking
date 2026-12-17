using System.Globalization;
using HorseBooking.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Pages;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    public CultureInfo DanishCulture => Danish;
    public int[] Hours { get; } = [15, 16, 17, 18, 19];
    public IReadOnlyList<Horse> Horses { get; private set; } = [];
    public DateOnly SelectedDate { get; private set; }
    public DateOnly PreviousDate => SelectedDate.AddDays(-1);
    public DateOnly NextDate => SelectedDate.AddDays(1);
    public Dictionary<(int HorseId, int Hour), string> RiderNames { get; private set; } = [];

    public async Task OnGetAsync([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        SelectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
        Horses = await db.Horses.AsNoTracking().OrderBy(horse => horse.Name).ToListAsync(cancellationToken);

        var activeBookings = await db.FixedBookings
            .AsNoTracking()
            .Where(booking => booking.DayOfWeek == SelectedDate.DayOfWeek
                && booking.StartDate <= SelectedDate
                && (booking.EndDate == null || booking.EndDate > SelectedDate))
            .Select(booking => new
            {
                booking.HorseId,
                booking.StartHour,
                RiderName = booking.Rider.Name
            })
            .ToListAsync(cancellationToken);

        RiderNames = activeBookings.ToDictionary(
            booking => (booking.HorseId, booking.StartHour),
            booking => booking.RiderName);
    }

    public string? RiderAt(Horse horse, int hour) =>
        RiderNames.TryGetValue((horse.Id, hour), out var rider) ? rider : null;
}
