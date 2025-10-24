using System.Text.Json.Serialization;

namespace PlacementGameService;

public class OpenBetsDTO : DTO
{
    [JsonIgnore]
    public required PlacementGame Game { get; set; }
    
    public required List<string> Options { get; set; }

    public OpenBetsDTO(){}
}
