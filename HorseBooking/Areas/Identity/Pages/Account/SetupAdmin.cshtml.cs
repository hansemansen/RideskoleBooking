using System.ComponentModel.DataAnnotations;
using HorseBooking.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HorseBooking.Areas.Identity.Pages.Account;

public class SetupAdminModel(
    IWebHostEnvironment environment,
    UserManager<IdentityUser> userManager) : PageModel
{
    private static readonly SemaphoreSlim SetupLock = new(1, 1);
    [BindProperty]
    public SetupInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanSetUpAsync()) return NotFound();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!await CanSetUpAsync()) return NotFound();
        if (!ModelState.IsValid) return Page();

        await SetupLock.WaitAsync();
        try
        {
            // Tjek igen under låsen, så parallelle formularindsendelser ikke opretter flere administratorer.
            if (!await CanSetUpAsync()) return NotFound();

            var user = new IdentityUser { UserName = Input.UserName.Trim() };
            var createResult = await userManager.CreateAsync(user, Input.Password);
            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            var roleResult = await userManager.AddToRoleAsync(user, AppRoles.Administrator);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                foreach (var error in roleResult.Errors) ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            return RedirectToPage("/Account/Login", new { area = "Identity", setup = "complete" });
        }
        finally
        {
            SetupLock.Release();
        }
    }

    private async Task<bool> CanSetUpAsync()
    {
        var address = HttpContext.Connection.RemoteIpAddress;
        if (!environment.IsDevelopment() || address is null || !System.Net.IPAddress.IsLoopback(address)) return false;
        var administrators = await userManager.GetUsersInRoleAsync(AppRoles.Administrator);
        return administrators.Count == 0;
    }

    public sealed class SetupInput
    {
        [Required, StringLength(64, MinimumLength = 3)]
        public string UserName { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), StringLength(100, MinimumLength = 12)]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
