using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("hostess_auth_infos")]
public class HostessAuthInfo
{
    [Key]
    [Column("id")]
    public int Id { get; set; }
 
    [Column("login")]
    public string Login { get; set; }
 
    [Column("password_hash")]
    public string PasswordHash { get; set; }
}