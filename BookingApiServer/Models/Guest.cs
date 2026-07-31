using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookingApiServer.Models;

[Table("guests")]
public class Guest
{
    [Key]
    [Column("id")]
    public int Id { get; set; }
 
    [Column("last_name")]
    public string LastName { get; set; }
 
    [Column("first_name")]
    public string FirstName { get; set; }
 
    [Column("middle_name")]
    public string MiddleName { get; set; }
 
    [Column("birthdate")]
    public DateOnly BirthDate { get; set; }
 
    [Column("document_number")]
    public string DocumentNumber { get; set; }
    
    [Column("is_registered")]
    public bool IsRegistered { get; set; }
 
    public GuestAuthInfo AuthInfo { get; set; }
}