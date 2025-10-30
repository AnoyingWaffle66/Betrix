namespace PlacementGameService;

using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using System.Text.Json;
using System.Text.Json.Nodes;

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
    [Route("/create-game")]
    public async Task<IActionResult> GetCreateGameScehma()
    {
        return StatusCode(200, DTO.GetJson(typeof(PlacementGameDTO)).ToString());
    }

    [HttpPost]
    [Route("/create-game")]
    public async Task<IActionResult> CreateGame([FromBody] PlacementGameDTO creationInfo)
    {
        PlacementGame game = _mapper.Map<PlacementGame>(creationInfo);

        var gameData = JsonDocument.Parse(JsonSerializer.Serialize(game));
        return StatusCode(200, gameData);
    }

    [HttpGet]
    [Route("/open-bets")]
    public async Task<IActionResult> GetOpenBetSchema()
    {
        return StatusCode(200, DTO.GetJson(typeof(OpenBetsDTO)).ToString());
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

        var returnData = new JsonObject { ["options"] = options };
        Console.WriteLine(returnData);

        return StatusCode(200, returnData);

    }

    [HttpGet]
    [Route("/verify-payout")]
    public async Task<IActionResult> GetPayoutSchema()
    {
        return StatusCode(200, DTO.GetJson(typeof(PayoutDTO)));
    }

    [HttpPost]
    [Route("/verify-payout")]
    public async Task<IActionResult> VerifyPayout([FromBody] PayoutDTO payoutData)
    {
        for (int i = 1; i <= payoutData.Placements.Count; i++)
        {
            if (!payoutData.Placements.ContainsValue(i)) return StatusCode(400, "Keys Must be sequential starting from one");
        }
        return StatusCode(200);
    }

    [HttpPost]
    [Route("/payout")]
    public async Task<IActionResult> Payout([FromBody] PayoutCalcDTO payoutData)
    {
        Dictionary<string, int> placements = JsonSerializer.Deserialize<Dictionary<string, int>>(payoutData.GameResults.GetProperty("placements").GetRawText())!;
        Dictionary<string, double> winners = new Dictionary<string, double>();
        foreach (Bet bet in payoutData.Bets)
        {
            if (placements.ContainsKey(bet.Option))
            {
                winners.Add(bet.UserId, bet.Amount * payoutData.GameData.PlacementMultipliers[placements[bet.Option]]);
            }
        }

        return StatusCode(200, winners);
        
    }

    [HttpGet]
    public async Task<IActionResult> test()
    {
        return StatusCode(200, _config["SERVICE_URL"]);
    }

}
