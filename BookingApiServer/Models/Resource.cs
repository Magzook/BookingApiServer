using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("resources")]
public class Resource
{
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; }

    [Column("short_description")]
    public string ShortDescription { get; set; }

    [Column("full_description")]
    public string FullDescription { get; set; }

    [Column("price_per_hour")]
    public int PricePerHour { get; set; }

    public ICollection<Image> Images { get; set; } = [];
    public ICollection<Property> Properties { get; set; } = [];
    public ICollection<Booking> Bookings { get; set; } = [];
}