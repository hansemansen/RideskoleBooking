using System.ComponentModel.DataAnnotations;
using HorseBooking.Data;
using HorseBooking.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace HorseBooking.Pages.Admin;

[Authorize(Roles = AppRoles.Administrator)]
public class HorsesModel(ApplicationDbContext db) : PageModel
{
    [BindProperty]
    public HorseInput Input { get; set; } = new();
    public IReadOnlyList<Horse> Horses { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken) => await LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        Input.Name = Input.Name?.Trim() ?? string.Empty;
        if (!ModelState.IsValid)
        {
            await LoadAsync(cancellationToken);
            return Page();
        }

        if (await db.Horses.AnyAsync(horse => horse.Name.ToLower() == Input.Name.ToLower(), cancellationToken))
        {
            ModelState.AddModelError("Input.Name", "Der findes allerede en hest med det navn.");
            await LoadAsync(cancellationToken);
            return Page();
        }

        db.Horses.Add(new Horse { Name = Input.Name });
        await db.SaveChangesAsync(cancellationToken);
        TempData["StatusMessage"] = "Hesten er oprettet.";
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Horses = await db.Horses.AsNoTracking().OrderBy(horse => horse.Name).ToListAsync(cancellationToken);

    public sealed class HorseInput
    {
        [Required, StringLength(80, MinimumLength = 1)]
        public string Name { get; set; } = string.Empty;
    }
}
