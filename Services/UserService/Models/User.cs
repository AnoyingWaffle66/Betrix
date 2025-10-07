namespace UserService;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class User
{

    [Key]
    [Column("UserId")]
    public int UserId { get; set; }

    [Required]
    [Column("email")]
    public string? Email { get; set; }

    [Required]
    [Column("username")]
    public string? Username { get; set; }

    [Required]
    [Column("password")]
    public string? Password { get; set; }

    public User() { }


}
