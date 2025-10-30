using System.ComponentModel.DataAnnotations;
using System.Reflection.Metadata;

namespace PlacementGameService;

public class PlacementGame
{
    public const string GameType = "PlacementGame";

    public required int MinOptions { get; set; }

    public required int MaxOptions { get; set; }

    public required Dictionary<int, double> PlacementMultipliers { get; set; }

    //public required ICollection<string> CurrentOptions { get; set; } = new List<string>();
    
    public PlacementGame(){}
    
}
