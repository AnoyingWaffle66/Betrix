namespace PlacementGameService;

using Microsoft.AspNetCore.Mvc;
using AutoMapper;


[Route("/")]
[ApiController]
public class PlacementGameHTTPController : ControllerBase
{
    private readonly IMapper _mapper;

    private readonly IConfiguration _config;

    public PlacementGameHTTPController( IMapper mapper, IConfiguration config)
    {
        _mapper = mapper;
        _config = config;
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
