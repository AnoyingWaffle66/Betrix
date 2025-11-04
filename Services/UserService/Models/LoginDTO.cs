namespace UserService;

using System.ComponentModel.DataAnnotations;

public class LoginDTO
{
    [Required]
    public string Identifier { get; set; } = "";
    [Required]
    public required string Password { get; set; }

    [Required]
    public required bool RememberMe { get; set; } = false;
    
    public LoginDTO(){}


}