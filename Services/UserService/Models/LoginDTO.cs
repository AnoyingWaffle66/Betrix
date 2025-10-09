namespace UserService;

using System.ComponentModel.DataAnnotations;

public class LoginDTO
{
    public string Username { get; set; } = "";
    public string Email { get; set; } = "";
    [Required]
    public required string Password { get; set; }

    [Required]
    public required bool RememberMe { get; set; } = false;
    
    public LoginDTO(){}


}