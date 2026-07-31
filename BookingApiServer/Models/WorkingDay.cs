using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("working_days")]
public class WorkingDay
{
    [Key]
    [Column("day")]
    public DateOnly Day { get; set; }

    public ICollection<Booking> Bookings { get; set; } = [];
}