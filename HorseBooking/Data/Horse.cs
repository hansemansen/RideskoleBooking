using System.ComponentModel.DataAnnotations;

namespace HorseBooking.Data;

public class Horse
{
    public int Id { get; set; }

    [Required, StringLength(80)]
    public string Name { get; set; } = string.Empty;

    public ICollection<FixedBooking> FixedBookings { get; set; } = new List<FixedBooking>();
}
