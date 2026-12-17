using System.ComponentModel.DataAnnotations;
using HorseBooking.Data;
using HorseBooking.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Pages.Admin;

[Authorize(Roles = AppRoles.Administrator)]
public class BookingsModel(ApplicationDbContext db, FixedBookingService bookingService) : PageModel
{
    public int[] Hours { get; } = [15, 16, 17, 18, 19];
    public IReadOnlyList<SelectListItem> HorseOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> RiderOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> WeekDayOptions { get; } = Enum.GetValues<DayOfWeek>()
        .Select(day => new SelectListItem(DayName(day), ((int)day).ToString()))
        .ToArray();
    public IReadOnlyList<FixedBooking> Bookings { get; private set; } = [];

    [BindProperty]
    public CreateBookingInput Input { get; set; } = new();

    [BindProperty]
    public EndBookingInput EndInput { get; set; } = new();

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Input.StartDate = DateOnly.FromDateTime(DateTime.Today);
        await LoadPageAsync(cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        ModelState.Remove(nameof(EndInput));
        ModelState.Remove($"{nameof(EndInput)}.BookingId");
        ModelState.Remove($"{nameof(EndInput)}.EndDate");
        if (Input.StartDate is null) ModelState.AddModelError("Input.StartDate", "Vælg første dato for bookingen.");
        if (Input.HorseId <= 0) ModelState.AddModelError("Input.HorseId", "Vælg en hest.");
        if (Input.RiderId <= 0) ModelState.AddModelError("Input.RiderId", "Vælg en rytter.");
        if (!Enum.IsDefined(Input.DayOfWeek)) ModelState.AddModelError("Input.DayOfWeek", "Vælg en gyldig ugedag.");
        if (Input.StartHour is < 15 or > 19) ModelState.AddModelError("Input.StartHour", "Vælg en gyldig starttid.");

        if (!ModelState.IsValid)
        {
            await LoadPageAsync(cancellationToken);
            return Page();
        }

        var booking = new FixedBooking
        {
            HorseId = Input.HorseId,
            RiderId = Input.RiderId,
            DayOfWeek = Input.DayOfWeek,
            StartHour = Input.StartHour,
            StartDate = Input.StartDate!.Value
        };

        var result = await bookingService.CreateAsync(booking, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await LoadPageAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = "Den faste booking er oprettet.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEndAsync(CancellationToken cancellationToken)
    {
        // Denne handler modtager kun afslutningsformularen; dens modelstate skal ikke
        // indeholde valideringsresultater fra den separate oprettelsesformular.
        ModelState.Clear();
        if (EndInput.BookingId <= 0) ModelState.AddModelError(string.Empty, "Vælg en booking, der skal afsluttes.");
        if (EndInput.EndDate is null) ModelState.AddModelError(string.Empty, "Vælg den første dato, hvor bookingen ikke længere gælder.");
        if (!ModelState.IsValid)
        {
            await LoadPageAsync(cancellationToken);
            return Page();
        }

        var result = await bookingService.EndAsync(EndInput.BookingId, EndInput.EndDate!.Value, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage!);
            await LoadPageAsync(cancellationToken);
            return Page();
        }

        TempData["StatusMessage"] = "Bookingen er afsluttet. Historikken før datoen er bevaret.";
        return RedirectToPage();
    }

    public static string DayName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => "Mandag",
        DayOfWeek.Tuesday => "Tirsdag",
        DayOfWeek.Wednesday => "Onsdag",
        DayOfWeek.Thursday => "Torsdag",
        DayOfWeek.Friday => "Fredag",
        DayOfWeek.Saturday => "Lørdag",
        DayOfWeek.Sunday => "Søndag",
        _ => "Ukendt"
    };

    public string WeekDayName(DayOfWeek day) => DayName(day);

    private async Task LoadPageAsync(CancellationToken cancellationToken)
    {
        HorseOptions = await db.Horses.AsNoTracking().OrderBy(horse => horse.Name)
            .Select(horse => new SelectListItem(horse.Name, horse.Id.ToString())).ToListAsync(cancellationToken);
        RiderOptions = await db.Riders.AsNoTracking().OrderBy(rider => rider.Name)
            .Select(rider => new SelectListItem(rider.Name, rider.Id.ToString())).ToListAsync(cancellationToken);
        Bookings = await db.FixedBookings.AsNoTracking()
            .Include(booking => booking.Horse)
            .Include(booking => booking.Rider)
            .OrderBy(booking => booking.DayOfWeek)
            .ThenBy(booking => booking.StartHour)
            .ThenBy(booking => booking.StartDate)
            .ToListAsync(cancellationToken);
    }

    public sealed class CreateBookingInput
    {
        public int HorseId { get; set; }
        public int RiderId { get; set; }
        public DayOfWeek DayOfWeek { get; set; }

        [Range(15, 19)]
        public int StartHour { get; set; } = 15;

        [Required]
        public DateOnly? StartDate { get; set; }
    }

    public sealed class EndBookingInput
    {
        public int BookingId { get; set; }

        public DateOnly? EndDate { get; set; }
    }
}
