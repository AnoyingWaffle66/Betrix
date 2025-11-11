namespace PlacementGameService;

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

public class OpenBetsDTO : DTO
{
    [SchemaIgnore]
    public required PlacementGameDTO GameData { get; set; }
    
    [Required]
    [Placeholder("foo, bar, john")]
    public required ICollection<string> Options { get; set; }
    
    [SchemaIgnore]
    public ICollection<string> CurrentOptions { get; set; } = new List<string>();

    public OpenBetsDTO(){}
}
