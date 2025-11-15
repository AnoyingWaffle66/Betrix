using System.ComponentModel.DataAnnotations;

namespace AdminService;

public class RoleChangeDTO
{
    [Required]
    public required string UserId { get; set; }

    [Required]
    public required string Role { get; set; }

}