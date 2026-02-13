namespace PlacementGameService;

using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Net;
using System.Security.Claims;

[Route("/")]
[ApiController]
public class PlacementGameHTTPController : ControllerBase
{
    private readonly IMapper _mapper;

    private readonly IConfiguration _config;
    private readonly JsonSerializerOptions _options;

    public PlacementGameHTTPController(IMapper mapper, IConfiguration config)
    {
        _mapper = mapper;
        _config = config;
        _options = JsonSerializerOptions.Default;
    }

    [HttpGet]
    [Route("/schema/{endpoint}")]
    public async Task<IActionResult> GetEndpointSchema(string endpoint)
    {
        Type dto = endpoint switch
        {
            "create-game" => typeof(PlacementGameDTO),
            "open-bets" => typeof(OpenBetsDTO),
            "verify-payout" => typeof(PayoutDTO),
            "bet" => typeof(BetDTO),
            _ => null!
        };
        if (dto == null) return StatusCode(404, "Endpoint Not Found");
        return StatusCode(200, DTO.GetJson(dto));
    }

    [HttpPost]
    [Route("/create-game")]
    public async Task<IActionResult> CreateGame([FromBody] PlacementGameDTO creationInfo)
    {
        PlacementGame game = _mapper.Map<PlacementGame>(creationInfo);

        var gameData = JsonDocument.Parse(JsonSerializer.Serialize(game));
        return StatusCode(200, gameData);
    }

    [HttpPost]
    [Route("/open-bets")]
    public async Task<IActionResult> OpenBets([FromBody] OpenBetsDTO openData)
    {
        Console.WriteLine(openData);

        var currentGame = _mapper.Map<PlacementGame>(openData.GameData);
        if (openData.Options.Count() < currentGame.MinOptions || openData.Options.Count() > currentGame.MaxOptions) return StatusCode(400, "Invalid Options Count");

        var options = new JsonArray();

        openData.Options.ToList().ForEach(option => options.Add(option)); ;
        string betStatusInfo = "Options: " + string.Join(", ", options);

        var returnData = new JsonObject() 
        {
            {"gameData", new JsonObject()
                {
                    {"options", options}
                }
            },
            {"betStatusInfo", betStatusInfo}
        };
        

        return StatusCode(200, returnData);

    }
    [HttpPost]
    [Route("/verify-payout")]
    public async Task<IActionResult> VerifyPayout([FromBody] PayoutDTO payoutData)
    {
        for (int i = 1; i <= payoutData.Placements.Count; i++)
        {
            if (!payoutData.Placements.ContainsValue(i)) return StatusCode(400, "Keys Must be sequential starting from one");
        }
        foreach (string winner in payoutData.Placements.Keys)
        {
            if (!payoutData.Options.Contains(winner)) return StatusCode(400, "Not all 'winner' in current options");
        }
        return StatusCode(200);
    }

    [HttpPost]
    [Route("/payout")]
    public async Task<IActionResult> Payout([FromBody] PayoutCalcDTO payoutData)
    {
        Dictionary<string, int> placements = JsonSerializer.Deserialize<Dictionary<string, int>>(payoutData.GameResults.GetProperty("Placements").GetRawText())!;
        Dictionary<string, double> winners = new Dictionary<string, double>();
        foreach (Bet bet in payoutData.Bets)
        {
            if (placements.ContainsKey(bet.Option))
            {
                if (winners.ContainsKey(bet.UserId))
                {
                    winners[bet.UserId] = winners[bet.UserId] + bet.Amount * payoutData.GameData.PlacementMultipliers[placements[bet.Option]];
                }
                else
                {
                    winners.Add(bet.UserId, bet.Amount * payoutData.GameData.PlacementMultipliers[placements[bet.Option]]);
                }
            }
        }

        return StatusCode(200, winners);

    }

    [HttpPost]
    [Route("/bet")]
    public async Task<IActionResult> CreateBet([FromBody] BetDTO betData)
    {
        Console.WriteLine(betData.Choice);
        if (!betData.Options.Contains(betData.Choice)) return StatusCode(400, "Invalid Option");
        var bet = new JsonObject
        {
            ["userId"] = betData.UserId,
            ["option"] = betData.Choice,
            ["amount"] = betData.Amount,
            ["debit"] = betData.Amount
        };

        return StatusCode(200, bet);
    }

    [HttpGet]
    public async Task<IActionResult> test()
    {
        return StatusCode(200, _config["SERVICE_URL"]);
    }

}
