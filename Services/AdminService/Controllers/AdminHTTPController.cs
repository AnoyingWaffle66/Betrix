namespace AdminService;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

[Route("/")]
[ApiController]
public class AdminHTTPController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _config;
    private readonly MongoDBCRUDController _mongoCRUDController;


    public AdminHTTPController(IConfiguration config, MongoDBCRUDController mongoCRUDCOntroller)
    {
        _config = config;
        _httpClient = new HttpClient();
        _mongoCRUDController = mongoCRUDCOntroller;
    }

/// <summary>
/// Creates a new Event for the admin who created the event
/// </summary>
/// <param name="newEventData">DTO representing the required data for creating a new event</param>
/// <returns>Status Code 200 + new event's Guid || Status Code 500 + error message </returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [Route("/create-event")]
    public async Task<IActionResult> CreateEvent([FromBody] NewEventDTO newEventData)
    {
        var adminId = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        Guid eventId = Guid.NewGuid();
        var doc = new BsonDocument()
        {
            {"event_id", eventId.ToString()},
            {"name", newEventData.EventName},
            {"description", newEventData.EventDescription},
            {"admins", new BsonArray{ adminId} },
            {"games", new BsonArray{ } },
        };

        return _mongoCRUDController.CreateEvent(doc) ? StatusCode(201, new { newEventID = eventId }) : StatusCode(500, new { error = "Error Inserting New Documetn into Database" });

    }

    /// <summary>
    /// Gets a list of all events in the system
    /// </summary>
    /// <returns>Status Code 200 + Json Document List of all event in the system</returns>
    [HttpGet]
    [Route("/events")]
    public async Task<IActionResult> GetEvents()
    {
        var events = _mongoCRUDController.GetEventsAsJson();
        return StatusCode(200, events);
    }
    
/// <summary>
/// Gets the create-game endpoint schema for a game of the specified type
/// </summary>
/// <param name="gameType">Name of the given Game Type</param>
/// <returns>Status Code 200 + create-game endpoint schema || Status Code 400 + error code  || Status Code 5xx + error code</returns>
    [HttpGet]
    [Authorize(Roles = "Admin")]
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

    /// <summary>
    /// Creates a Game of Game Type registerd to the Event with Event ID
    /// </summary>
    /// <param name="gameType">The type of the Game to be created</param>
    /// <param name="eventId">The event to add the game to</param>
    /// <returns></returns>
    [Authorize(Roles = "Admin")]
    [HttpPost]
    [Route("/create-game/{gameType}/{eventId}")]
    public async Task<IActionResult> CreateGame(string gameType, string eventId)
    {

        return StatusCode(200);
    }

    /// <summary>
    /// Gets a list of all available game types from the registration service
    /// </summary>
    /// <returns>Status Code 200 + list of game types</returns>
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
    [Route("/test")]
    public async Task<IActionResult> Test()
    {
        return StatusCode(200);
    }
}
