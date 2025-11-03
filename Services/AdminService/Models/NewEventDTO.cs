using System.ComponentModel.DataAnnotations;

namespace AdminService;

public class NewEventDTO
{
    [Required]
    public required string EventName { get; set; }
    
    [Required]
    public required string EventDescription { get; set; }

    [Required]
    public required int StartingBalance { get; set; }
    
    public NewEventDTO(){}

}
