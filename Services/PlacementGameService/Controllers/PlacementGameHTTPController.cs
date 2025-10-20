namespace PlacementGameService;

using Microsoft.AspNetCore.Mvc;
using AutoMapper;
using System.Text.Json;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;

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
    [Route("create-game")]
    public async Task<IActionResult> GetCreateGameScehma()
    {
        return StatusCode(200, DTO.GetJson(typeof(CreateDTO)).ToString());
    }

    //[Authorize(Roles = "admin")]
    [HttpPost]
    [Route("create-game")]
    public async Task<IActionResult> CreateGame([FromBody] CreateDTO creationInfo)
    {
        _mapper.Map<PlacementGame>(creationInfo);
        return StatusCode(200);
    }


    [HttpGet]
    public async Task<IActionResult> test()
    {
        return StatusCode(200, _config["SERVICE_URL"]);
    }

}
