using System.Text.Json.Serialization;

namespace PlacementGameService;

public class OpenBetsDTO : DTO
{
    [SchemaIgnore]
    public required PlacementGameDTO GameData { get; set; }
    
    public required ICollection<string> Options { get; set; }
    
    [SchemaIgnore]
    public ICollection<string> CurrentOptions { get; set; } = new List<string>();

    public OpenBetsDTO(){}
}
