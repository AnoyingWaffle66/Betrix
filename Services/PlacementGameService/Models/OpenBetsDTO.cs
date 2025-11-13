namespace PlacementGameService;

using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

public class OpenBetsDTO : DTO
{
    [SchemaIgnore]
    public required PlacementGameDTO GameData { get; set; }
    
    [Required]
    [SchemaIgnore]
    [JsonIgnore]
    public ICollection<string> Options { get; set; } = new List<string>();
    
    [JsonPropertyName("Options")]
    [Placeholder("foo, bar, john")]
    public string OptionsString
    {
        get
        {
            return string.Join(", ", Options);
        }
        set
        {
            Options = value.Split(", ").ToList<string>();
        }
    }
    
    [SchemaIgnore]
    public ICollection<string> CurrentOptions { get; set; } = new List<string>();

    public OpenBetsDTO(){}
}
