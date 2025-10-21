using System.ComponentModel.DataAnnotations;

namespace AdminService;

public class NewEventDTO
{
    [Required]
    public required string EventName { get; set; }
    
    [Required]
    public required string EventDescription { get; set; }
    
    public NewEventDTO(){}

}
