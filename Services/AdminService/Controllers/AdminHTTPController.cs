namespace AdminService;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

[Route("/")]
[ApiController]
public class AdminHTTPController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    

    public AdminHTTPController(IConfiguration config)
    {
        _config = config;
        _httpClient = new HttpClient();
    }

    [HttpGet]
    [Route("/games")]
    public async Task<IActionResult> GetRegisteredGames()
    {
        try
        {
            var response = await _httpClient.GetAsync("http://registryservice:5000/registered");
            response.EnsureSuccessStatusCode();
            var responseBody = await response.Content.ReadAsStringAsync();
            return StatusCode(200, responseBody);

        }
        catch (HttpRequestException e)
        {
            Console.WriteLine(e);
            int statusCode = (int)e.StatusCode!;
            if (statusCode >= 500)
            {
                return StatusCode(502, "Upstream Service Error");
            }
            else
            {
                return StatusCode(statusCode);
            }
        }
        catch
        {
            return StatusCode(500);
        }
    }

    [HttpPost]
    [Route("/create")]
    public async Task<IActionResult> CreateGame(string gameType)
    {
        return StatusCode(200);
    }

    [HttpGet]
    [Route("/test")]
    public async Task<IActionResult> Test()
    {
        return StatusCode(200);
    }
}
