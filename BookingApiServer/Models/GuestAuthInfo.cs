using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("guests_auth_infos")]
public class GuestAuthInfo
{
    [Key]
    [Column("guest_id")]
    public int GuestId { get; set; }
 
    [Column("email")]
    public string Email { get; set; }
 
    [Column("password_hash")]
    public string PasswordHash { get; set; }
 
    [ForeignKey(nameof(GuestId))]
    public Guest Guest { get; set; } = null!;
}