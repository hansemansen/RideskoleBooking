using System.ComponentModel.DataAnnotations;

namespace HorseBooking.Data;

public class FixedBooking
{
    public int Id { get; set; }

    public int HorseId { get; set; }
    public Horse Horse { get; set; } = null!;

    public int RiderId { get; set; }
    public Rider Rider { get; set; } = null!;

    public DayOfWeek DayOfWeek { get; set; }

    [Range(15, 19)]
    public int StartHour { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }
}
