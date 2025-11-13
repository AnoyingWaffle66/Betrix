namespace PlacementGameService;

using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public class PayoutDTO : DTO
{
    [Required]
    [SchemaIgnore]
    public required PlacementGame GameData { get; set; }

    [SchemaIgnore]
    [JsonIgnore]
    public ICollection<string> Options { get; set; } = [];

    [Required]
    [SchemaIgnore]
    public Dictionary<string, ICollection<string>> GameBetsData
    {
        get
        {
            return new Dictionary<string, ICollection<string>>
            {
                { "options", Options }
            };
        }
        set
        {
            List<string> options = [.. value.GetValueOrDefault("options")!];
            Options = options;
        }
    }


    [Required]
    [Placeholder("{\"foo\":1, \"bar\":2}")]
    public required Dictionary<string, int> Placements { get; set; }

}