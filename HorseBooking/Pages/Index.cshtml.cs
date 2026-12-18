using System.Globalization;
using HorseBooking.Data;
using HorseBooking.Security;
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
    public bool CanEdit => User?.IsInRole(AppRoles.Administrator) == true;
    public record Choice(int Id, string Name);
    public IReadOnlyList<Choice> Riders { get; private set; } = [];
    public record Slot(int FixedId, string? Original, int CancellationId, int SingleId, string? SingleName)
    {
        public string? Name => SingleName ?? (CancellationId == 0 ? Original : null);
    }

    private readonly Dictionary<(int Horse, int Hour), Slot> slots = [];
    public Slot SlotAt(Horse horse, int hour) => slots.GetValueOrDefault((horse.Id, hour)) ?? new(0, null, 0, 0, null);
    public string? RiderAt(Horse horse, int hour) => SlotAt(horse, hour).Name;

    public async Task OnGetAsync([FromQuery] DateOnly? date, CancellationToken cancellationToken)
    {
        SelectedDate = date ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Copenhagen"));
        Horses = await db.Horses.AsNoTracking().OrderBy(h => h.Name).ToListAsync(cancellationToken);
        if (CanEdit)
            Riders = await db.Riders.OrderBy(r => r.Name).ThenBy(r => r.Id)
                .Select(r => new Choice(r.Id, r.Name)).ToListAsync(cancellationToken);

        slots.Clear();
        var regular = await db.OnDate(SelectedDate).Select(b => new
        {
            b.Id, b.HorseId, b.StartHour, b.Rider.Name,
            CancellationId = db.Cancellations.Where(c => c.FixedBookingId == b.Id && c.Date == SelectedDate)
                .Select(c => c.Id).FirstOrDefault()
        }).ToListAsync(cancellationToken);
        foreach (var b in regular)
            slots[(b.HorseId, b.StartHour)] = new(b.Id, b.Name, b.CancellationId, 0, null);

        var singles = await db.SingleBookings.Where(b => b.Date == SelectedDate)
            .Select(b => new { b.Id, b.HorseId, b.StartHour, b.Rider.Name }).ToListAsync(cancellationToken);
        foreach (var b in singles)
        {
            var key = (b.HorseId, b.StartHour);
            var slot = slots.GetValueOrDefault(key) ?? new Slot(0, null, 0, 0, null);
            slots[key] = slot with { SingleId = b.Id, SingleName = b.Name };
        }
    }

    public async Task<IActionResult> OnPostAsync([FromServices] DayBookingService service,
        DateOnly date, int horseId, int hour, string operation, int targetId, int? riderId, CancellationToken ct)
    {
        if (!CanEdit) return Forbid();
        if (!ModelState.IsValid || date == default) return BadRequest();
        var result = await service.ChangeAsync(date, horseId, hour, operation,
            operation == "book" ? riderId ?? 0 : targetId, ct);
        if (!result.Succeeded) TempData["BookingError"] = result.ErrorMessage;
        return RedirectToPage("/Index", new { date = date.ToString("yyyy-MM-dd") });
    }
}
