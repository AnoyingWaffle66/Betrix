namespace UserService;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

[Table("user")]
public class User
{

    [Key]
    [Column("userId")]
    public string UserId { get; set; } = Guid.NewGuid().ToString();
    
    [Required]
    [Column("firstName")]
    public required string FirstName { get; set; }

    [Required]
    [Column("lastName")]
    public required string LastName { get; set; }

    [Required]
    [Column("email")]
    public required string Email { get; set; }

    [Required]
    [Column("username")]
    public required string Username { get; set; }

    [Required]
    [Column("password")]
    public required string Password { get; set; }
    [Required]
    [Column("role")]
    public string Role { get; set; } = "user";

    [Required]
    [Column("isActive")]
    public bool IsActive { get; set; } = true;

    public User() { }


}
