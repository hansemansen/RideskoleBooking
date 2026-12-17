using System.ComponentModel.DataAnnotations;

namespace HorseBooking.Data;

public class Rider
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(64)]
    public string PhoneNumber { get; set; } = string.Empty;

    public ICollection<FixedBooking> FixedBookings { get; set; } = new List<FixedBooking>();
}
