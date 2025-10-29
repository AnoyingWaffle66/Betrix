namespace PlacementGameService;

using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;


public class PayoutDTO : DTO
{
    [Required]
    [SchemaIgnore]
    public required PlacementGame GameData { get; set; }
    
    
    [Required]
    [SchemaIgnore]
    public required Dictionary<string, int> Placements { get; set; }

}