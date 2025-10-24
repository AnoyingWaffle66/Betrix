namespace PlacementGameService;

using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using System.Text.Json;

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
        return StatusCode(200, DTO.GetJson(typeof(CreateDTO)).ToString());
    }

    [HttpPost]
    [Route("/create-game")]
    public async Task<IActionResult> CreateGame([FromBody] CreateDTO creationInfo)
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


    [HttpGet]
    public async Task<IActionResult> test()
    {
        return StatusCode(200, _config["SERVICE_URL"]);
    }

}
