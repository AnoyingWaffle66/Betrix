using System.ComponentModel.DataAnnotations;

namespace UserService;

public class RegisterDTO
{
    [Required]
    public required string FirstName { get; set; }
    [Required]
    public required string LastName { get; set; }
    [Required]
    public required string Username { get; set; }
    [Required]
    public required string Email { get; set; }
    [Required]
    public required string Password { get; set; }

    public RegisterDTO() { }

}