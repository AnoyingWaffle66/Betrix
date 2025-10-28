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
        //var body = await new StreamReader(Request.Body).ReadToEndAsync();
        Console.WriteLine(openData);

        var currentGame = _mapper.Map<PlacementGame>(openData.GameData);
        if (openData.Options.Count() < currentGame.MinOptions || openData.Options.Count() > currentGame.MaxOptions) return StatusCode(400, "Invalid Options Count");

        var options = new JsonArray();

        openData.Options.ToList().ForEach(option => options.Add(option));;

        var returnData = new JsonObject {["options"] = options};
        Console.WriteLine(returnData);

        return StatusCode(200, returnData);
        
    }

    [HttpGet]
    public async Task<IActionResult> test()
    {
        return StatusCode(200, _config["SERVICE_URL"]);
    }

}
