namespace PlacementGameService;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

public class CreateDTO : IValidatableObject
{
    [Required]
    public required int MinOptions { get; set; }

    [Required]
    public required int MaxOptions { get; set; }

    [Required]
    public required Dictionary<int, double> PlacmentMultipliers { get; set; }


    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (PlacmentMultipliers.Count < 1 || PlacmentMultipliers.Count > MaxOptions) yield return new ValidationResult("Invalid number of Placment Multiplyer");

        if (!PlacmentMultipliers.ContainsKey(1)) yield return new ValidationResult("Placment Multiplyer Does Not Container First Place");
        
        for (int i = 1; i <= PlacmentMultipliers.Count; i++)
        {
            if (!PlacmentMultipliers.ContainsKey(i)) yield return new ValidationResult("Placment Multipliers Not Contiguous");
        }
    }

    public CreateDTO() { }
}
