namespace UserService;

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class User
{

    [Key]
    [Column("userId")]
    public int UserId { get; set; }
    
    [Required]
    [Column("firstName")]
    public string? FirstName { get; set; }

    [Required]
    [Column("lastName")]
    public string? LastName { get; set; }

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
