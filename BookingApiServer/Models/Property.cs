using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("properties")]
public class Property
{
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public string Name { get; set; } = null!;

    public ICollection<Resource> Resources { get; set; } = [];
}