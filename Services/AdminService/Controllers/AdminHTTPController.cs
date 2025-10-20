namespace AdminService;

using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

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

    [HttpGet]
    [Route("/create-game/{gameType}")]
    public async Task<IActionResult> GetCreateGameInfo(string gameType)
    {
        try
        {
            var urlResponse = await _httpClient.GetAsync($"http://registryservice:5000/registered/{gameType}/url");
            urlResponse.EnsureSuccessStatusCode();
            var url = await urlResponse.Content.ReadAsStringAsync();

            url = url?.Trim();

            if (string.IsNullOrEmpty(url))
            {
                return StatusCode(400, "URL or Schema endpoint is null or empty for given service");
            }

            var basePath = new Uri(url);
            var fullPath = new Uri(basePath, "/create-game");


            var schemaResponse = await _httpClient.GetAsync(fullPath);
            schemaResponse.EnsureSuccessStatusCode();
            var schema = await schemaResponse.Content.ReadAsStringAsync();
            return StatusCode(200, schema);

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
    [Route("/create-game/{gameType}/eventId")]
    public async Task<IActionResult> CreateGame(string gameType, string eventId)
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
