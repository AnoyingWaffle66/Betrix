namespace PlacementGameService;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable
public class PlacementGameDTO : DTO, IValidatableObject
{
    [Required]
    [DisplayName("Minimum Options")]
    [Placeholder("1")]
    public required int MinOptions { get; set; }

    [Required]
    [DisplayName("Maximum Options Options")]
    [Placeholder("5")]
    public required int MaxOptions { get; set; }
    
    [Required]
    [JsonIgnore]
    [SchemaIgnore]
    public required Dictionary<int, double> PlacementMultipliers { get; set; }

    [Required]
    [JsonPropertyName("PlacementMultipliers")]
    [DisplayName("Placement Multipliers (placement, multiplier)")]
    [Placeholder("{\"1\":1, \"2\":0.5, \"3\":0}")]
    [ExpectedKey(typeof(int))]
    public Dictionary<string, double> PlacementMultipliersJson
    {
        get
        {
            return (PlacementMultipliers ?? new Dictionary<int, double>()).ToDictionary(
                pair => pair.Key.ToString(),
                pair => pair.Value
                );
        }
        set
        {
            PlacementMultipliers = new Dictionary<int, double>();
            foreach (var val in value)
            {
                try
                {
                    PlacementMultipliers.Add(int.Parse(val.Key), val.Value);
                }
                catch (FormatException)
                {
                    throw new JsonException($"Invalid placement multiplier key: '{val.Key}' is not a valid integer.");
                }
                catch (OverflowException)
                {
                    throw new JsonException($"Invalid placement multiplier key: '{val.Key}' is outside the range of an integer.");
                }
            }
        }
    }



    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PlacementMultipliers.Count < 1 || PlacementMultipliers.Count > MaxOptions) yield return new ValidationResult("Invalid number of Placment Multiplyer");

        if (!PlacementMultipliers.ContainsKey(1)) yield return new ValidationResult("Placment Multiplyer Does Not Container First Place");

        for (int i = 1; i <= PlacementMultipliers.Count; i++)
        {
            if (!PlacementMultipliers.ContainsKey(i)) yield return new ValidationResult("Placment Multipliers Not Contiguous");
        }

        if (MinOptions <= 0) yield return new ValidationResult("Min Options Must be at least two");
        if (MinOptions > MaxOptions) yield return new ValidationResult("Min Options Must be less than or equal to Max Options");
    }

    public PlacementGameDTO() { }
}
