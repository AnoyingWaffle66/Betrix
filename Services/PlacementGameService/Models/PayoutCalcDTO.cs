namespace PlacementGameService;

using System.Text.Json.Serialization;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;


public class PayoutCalcDTO : DTO
{
    public required PlacementGame GameData { get; set; }

    [Required]
    [SchemaIgnore]
    [DisplayName("Game Results")]
    public required JsonElement GameResults { get; set; }

    [Required]
    [SchemaIgnore]
    public required ICollection<Bet> Bets { get; set; }


}
