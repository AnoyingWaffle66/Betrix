namespace PlacementGameService;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;

#nullable enable
public class PlacementGameDTO : DTO, IValidatableObject
{
    [Required]
    public required int MinOptions { get; set; }

    [Required]
    public required int MaxOptions { get; set; }
    
    [Required]
    [JsonIgnore]
    [SchemaIgnore]
    public required Dictionary<int, double> PlacmentMultipliers { get; set; }

    [Required]
    [JsonPropertyName("PlacmentMultipliers")]
    [ExpectedKey(typeof(int))]
    public Dictionary<string, double> PlacmentMultipliersJson
    {
        get
        {
            return (PlacmentMultipliers ?? new Dictionary<int, double>()).ToDictionary(
                pair => pair.Key.ToString(),
                pair => pair.Value
                );
        }
        set
        {
            PlacmentMultipliers = new Dictionary<int, double>();
            foreach (var val in value)
            {
                try
                {
                    PlacmentMultipliers.Add(int.Parse(val.Key), val.Value);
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
        if (PlacmentMultipliers.Count < 1 || PlacmentMultipliers.Count > MaxOptions) yield return new ValidationResult("Invalid number of Placment Multiplyer");

        if (!PlacmentMultipliers.ContainsKey(1)) yield return new ValidationResult("Placment Multiplyer Does Not Container First Place");

        for (int i = 1; i <= PlacmentMultipliers.Count; i++)
        {
            if (!PlacmentMultipliers.ContainsKey(i)) yield return new ValidationResult("Placment Multipliers Not Contiguous");
        }

        if (MinOptions <= 0) yield return new ValidationResult("Min Options Must be at least two");
        if (MinOptions > MaxOptions) yield return new ValidationResult("Min Options Must be less than or equal to Max Options");
    }

    public PlacementGameDTO() { }
}
