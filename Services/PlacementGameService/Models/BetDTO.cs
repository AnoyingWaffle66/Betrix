namespace PlacementGameService;

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Collections.Generic;

public class BetDTO : DTO
{
    [Required]
    [SchemaIgnore]
    public required string UserId { get; set; }

    [Required]
    [Placeholder("foo")]
    public required string Choice { get; set; }
    
    [Required]
    [Placeholder("10")]
    public required int Amount { get; set; }

    [SchemaIgnore]
    [JsonIgnore]
    public ICollection<string> Options { get; set; } = [];

    [Required]
    [SchemaIgnore]
    public Dictionary<string, ICollection<string>> GameData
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

    public BetDTO() { }

}
