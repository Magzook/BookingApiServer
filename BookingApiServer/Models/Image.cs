using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("images")]
public class Image
{
    [Column("id")]
    public int Id { get; set; }

    [Column("resource_id")]
    public int ResourceId { get; set; }

    [Column("id_in_storage")]
    public string IdInStorage { get; set; } = null!;

    [Column("order")]
    public int Order { get; set; }

    [ForeignKey(nameof(ResourceId))]
    public Resource Resource { get; set; } = null!;
}