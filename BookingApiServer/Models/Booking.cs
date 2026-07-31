using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("bookings")]
public class Booking
{
    [Column("id")]
    public int Id { get; set; }

    [Column("resource_id")]
    public int ResourceId { get; set; }
    
    [ForeignKey(nameof(ResourceId))]
    public Resource Resource { get; set; }
    
    [Column("time_from")]
    public TimeOnly TimeFrom { get; set; }

    [Column("duration_minutes")]
    public int DurationMinutes { get; set; }

    [Column("price")]
    public decimal Price { get; set; }

    [Column("guest_id")]
    public int GuestId { get; set; }
    
    [ForeignKey(nameof(GuestId))]
    public Guest Guest { get; set; }

    [Column("day")]
    public DateOnly Day { get; set; }
    
    [ForeignKey(nameof(Day))]
    public WorkingDay WorkingDay { get; set; }
}