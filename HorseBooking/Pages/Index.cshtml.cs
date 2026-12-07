using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HorseBooking.Pages;

public class IndexModel : PageModel
{
    private static readonly CultureInfo Danish = CultureInfo.GetCultureInfo("da-DK");
    public CultureInfo DanishCulture => Danish;
    public int[] Hours { get; } = [15, 16, 17, 18, 19];
    public string[] Horses { get; } = ["Stjerne", "Måne", "Birk", "Luna", "Sol", "Storm", "Freja", "Balder", "Nora", "Torden"];
    private static readonly string[] SampleRiders = ["Pia", "Noah", "Alma", "Emil", "Sofie", "Mikkel", "Ida", "Oliver", "Clara", "Malthe"];
    public DateOnly SelectedDate { get; private set; }
    public DateOnly PreviousDate => SelectedDate.AddDays(-1);
    public DateOnly NextDate => SelectedDate.AddDays(1);

    public void OnGet([FromQuery] DateOnly? date)
    {
        // Start med dagens lokale dato, og gør ellers datoen i URL'en genindlæselig og delbar.
        SelectedDate = date ?? DateOnly.FromDateTime(DateTime.Today);
    }

    public string RiderAt(string horse, int hour)
    {
        var horseIndex = Array.IndexOf(Horses, horse);
        var hourIndex = Array.IndexOf(Hours, hour);
        return SampleRiders[(horseIndex * Hours.Length + hourIndex) % SampleRiders.Length];
    }
}
