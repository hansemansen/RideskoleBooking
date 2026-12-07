using HorseBooking.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HorseBooking.Pages.Admin;

[Authorize(Roles = AppRoles.Administrator)]
public class IndexModel : PageModel
{
    public void OnGet() { }
}
