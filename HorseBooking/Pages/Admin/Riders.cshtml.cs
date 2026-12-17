using System.ComponentModel.DataAnnotations;
using HorseBooking.Data;
using HorseBooking.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Pages.Admin;

[Authorize(Roles = AppRoles.Administrator)]
public class RidersModel(ApplicationDbContext db) : PageModel
{
    [BindProperty]
    public RiderInput Input { get; set; } = new();
    public IReadOnlyList<Rider> Riders { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Input.Name = Input.Name?.Trim() ?? string.Empty;
        Input.PhoneNumber = Input.PhoneNumber?.Trim() ?? string.Empty;
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        db.Riders.Add(new Rider { Name = Input.Name, PhoneNumber = Input.PhoneNumber });
        await db.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Rytteren er oprettet.";
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Riders = await db.Riders.AsNoTracking().OrderBy(rider => rider.Name).ToListAsync(cancellationToken);

    public sealed class RiderInput
    {
        [Required, StringLength(100, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(64, MinimumLength = 1)]
        public string PhoneNumber { get; set; } = string.Empty;
    }
}
