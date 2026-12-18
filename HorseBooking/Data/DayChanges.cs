namespace HorseBooking.Data;

public class Cancellation
{
    public int Id { get; set; }
    public int FixedBookingId { get; set; }
    public DateOnly Date { get; set; }
}

public class SingleBooking
{
    public int Id { get; set; }
    public int HorseId { get; set; }
    public int RiderId { get; set; }
    public Rider Rider { get; set; } = null!;
    public DateOnly Date { get; set; }
    public int StartHour { get; set; }
}
