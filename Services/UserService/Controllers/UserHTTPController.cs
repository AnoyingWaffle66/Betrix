namespace UserService;

using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MySql.Data.MySqlClient;
using System.Text.Json;
using System.Text.Json.Nodes;
using Org.BouncyCastle.Bcpg;
using Org.BouncyCastle.Utilities;
using System.Configuration;
using Org.BouncyCastle.Asn1.Iana;

[Route("/")]
[ApiController]
public class UserHTTPController : ControllerBase
{
    private readonly UserDBContext _dbContext;

    private readonly IMapper _mapper;

    private readonly IConfiguration _config;

    private readonly MongoDBCRUDController _mongoDBCRUDController;

    private readonly RedisCRUDController _redisCRUDController;

    private readonly HttpClient _httpClient;

    public UserHTTPController(UserDBContext dbContext, IMapper mapper, IConfiguration config, MongoDBCRUDController mongoDBCRUDController, HttpClient httpClient, RedisCRUDController redisCRUDController)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _config = config;
        _mongoDBCRUDController = mongoDBCRUDController;
        _httpClient = httpClient;
        _redisCRUDController = redisCRUDController;
    }

    [HttpPost]
    [Route("/register")]
    public async Task<IActionResult> SignUp([FromBody] RegisterDTO registerData)
    {
        try
        {
            if (_dbContext.Users.Any(u => u.Email.ToLower() == registerData.Email.ToLower() || u.Username.ToLower() == registerData.Username.ToLower())) return StatusCode(409, "User exists with given Username or Email");
            if (!Regex.IsMatch(registerData.Email.Trim(), @"^[^@\s]+@(student\.)?neumont\.edu$", RegexOptions.IgnoreCase)) return StatusCode(422, "Email not part of the correct domain");
            if (!Regex.IsMatch(registerData.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*\W).{8,}$")) return StatusCode(400, "Password does not meet requirements");
        }
        catch (MySqlException e)
        {
            Console.WriteLine(e);
            return StatusCode(500, "Database Error");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);
        }

        User user = _mapper.Map<User>(registerData);

        user.Password = Utils.GetHashedString(user.Password);

        try
        {
            await _dbContext.Users.AddAsync(user);
            await _dbContext.SaveChangesAsync();
            return StatusCode(201);
        }
        catch (MySqlException e)
        {
            Console.WriteLine(e);
            return StatusCode(500, "Database Error");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);
        }

    }

    [HttpPost]
    [Route("/signin")]
    public async Task<IActionResult> Login([FromBody] LoginDTO loginInfo)
    {
        User? user;
        try
        {
            user = await _dbContext.Users.FirstOrDefaultAsync(u => u.Username.ToLower() == loginInfo.Identifier.ToLower() || u.Email.ToLower() == loginInfo.Identifier.ToLower() && u.Password == Utils.GetHashedString(loginInfo.Password));
        }
        catch (MySqlException e)
        {
            Console.WriteLine(e);
            return StatusCode(500, "Database Error");
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);
        }

        if (user == null) return StatusCode(401);
        Console.WriteLine($"here: {_config["JWT_KEY"]}, {_config["JWT_ISSUER"]}, {_config["JWT_AUDIENCE"]}");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT_KEY"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim("sub", user.UserId),
            new Claim("iat", new DateTimeOffset(DateTime.UtcNow).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new Claim("role", user.Role)
        };

        var token = new JwtSecurityToken(
            issuer: _config["JWT_ISSUER"],
            audience: _config["JWT_AUDIENCE"],
            claims: claims,
            expires: loginInfo.RememberMe ? DateTime.UtcNow.AddDays(30) : DateTime.UtcNow.AddHours(10),
            signingCredentials: creds
        );

        return StatusCode(201, new JwtSecurityTokenHandler().WriteToken(token));

    }

    [HttpGet]
    [Authorize]
    [Route("/events")]
    public async Task<IActionResult> FindGames()
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(401);
        return StatusCode(200, _mongoDBCRUDController.GetEventsAsJson(userId));
    }

    [HttpGet]
    [Authorize]
    [Route("/my-events")]
    public async Task<IActionResult> GetUserEvents()
    {
        var userId = User.FindFirstValue("sub");
        return (userId == null) ? StatusCode(401) : StatusCode(200, _mongoDBCRUDController.GetUserEventsAsJson(userId));
    }

    [HttpGet]
    [Authorize]
    [Route("/my-event-data/{eventId}")]
    public async Task<IActionResult> GetUserEventData(string eventId)
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(401);
        if (!_mongoDBCRUDController.DoesEventExist(eventId)) return StatusCode(404);
        if (!_mongoDBCRUDController.IsUserRegistered(userId, eventId)) return StatusCode(409, "User Not Registered");
        //var data = _mongoDBCRUDController.GetUserEventData(userId, eventId);
        return StatusCode(200, _mongoDBCRUDController.GetUserEventData(userId, eventId));

    }

    [HttpPost]
    [Authorize]
    [Route("/event-register/{eventId}")]
    public async Task<IActionResult> RegisterToEvent(string eventId)
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(400, "Invalid JWT");
        if (!_mongoDBCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        if (_mongoDBCRUDController.IsUserRegistered(userId, eventId)) return StatusCode(409, "User Already Registered");
        if (!_mongoDBCRUDController.IsEventOpen(eventId)) return StatusCode(409, "Event Not Open");
        return _mongoDBCRUDController.AddUserToEvent(userId, eventId) ? StatusCode(200) : StatusCode(500);

    }

    [HttpGet]
    [Route("/games/{eventId}")]
    public async Task<IActionResult> GetGameForEvent(string eventId)
    {
        if (!_mongoDBCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        return StatusCode(200, _mongoDBCRUDController.GetGamesForEventAsJson(eventId));
    }

    [HttpGet]
    [Route("/game/{eventId}/{gameId}")]
    public async Task<IActionResult> GetGameInfo(string eventId, string gameId)
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(400, "Invalid JWT");
        if (!_mongoDBCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        if (!_mongoDBCRUDController.IsUserRegistered(userId, eventId)) return StatusCode(401);
        if (!_mongoDBCRUDController.IsGameInEvent(eventId, gameId)) return StatusCode(404);
        var data = _mongoDBCRUDController.GetGameDataById(eventId, gameId);
        return StatusCode(200, data);

    }
    
    [HttpGet]
    [Route("/bet-status-info/{gameId}")]
    public async Task<IActionResult> GetBetStatusInfo(string gameId)
    {
        return StatusCode(200, new {message = _mongoDBCRUDController.GetGameBetStatusInfo(gameId)});
    }

    [HttpGet]
    [Authorize]
    [Route("/bet-schema/{eventId}/{gameId}")]
    public async Task<IActionResult> GetBetSchema(string eventId, string gameId)
    {
        try
        {
            var gameType = _mongoDBCRUDController.GetGameTypeFromEventAndGameIDs(eventId, gameId);
            if (gameType == null) return StatusCode(404);
            var fullPath = await GetURL(gameType, "/schema/bet");
            Console.WriteLine(fullPath);
            var schemaResponse = await _httpClient.GetAsync(fullPath);

            schemaResponse.EnsureSuccessStatusCode();
            var schema = JsonNode.Parse(await schemaResponse.Content.ReadAsStringAsync())!.AsArray();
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
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500);

        }
    }


        [HttpPost]
        [Authorize]
        [Route("/bet/{eventId}/{gameId}")]
        public async Task<IActionResult> PlaceBet(string eventId, string gameId)
        {
            try
            {
                var userId = User.FindFirstValue("sub");
                if (!_mongoDBCRUDController.IsUserRegistered(userId!, eventId)) return StatusCode(403, "User Not Registered to Event Game is Part Of");

                if (!_redisCRUDController.IsOpen(gameId)) return StatusCode(409, "Game not open for bets");

                var gameType = _mongoDBCRUDController.GetGameTypeFromEventAndGameIDs(eventId, gameId);
                if (gameType == null) return StatusCode(404, "Event Or Game Not Found");
                var reqBody = new StreamContent(Request.Body);

                if (!string.IsNullOrEmpty(Request.ContentType)) reqBody.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType);
                var reqBodyJson = await new StreamReader(reqBody.ReadAsStream()).ReadToEndAsync();

                var url = await GetURL(gameType, "/bet");

                var gameData = _redisCRUDController.GetGameData(gameId).ToJsonString();

                var body = ParseBodyAndAppend(reqBodyJson, "gameData", gameData);
                body["userId"] = userId;
                Console.WriteLine(body);
                var bodyContext = new StringContent(body.ToString(), Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(url, bodyContext);
                response.EnsureSuccessStatusCode();
                var betData = await response.Content.ReadAsStringAsync();

                var betDataJson = JsonNode.Parse(betData)!.AsObject();
                int debit = int.Parse(betDataJson["debit"]!.ToString());

                if (!_mongoDBCRUDController.UserHasFunds(eventId, userId!, debit)) return StatusCode(409, "Insufficient Funds");

                return (_redisCRUDController.SaveBet(gameId, betData) && _mongoDBCRUDController.TakeBetMoney(eventId, userId!, debit)) ? StatusCode(200) : StatusCode(500, "Database Error");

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
                    Console.WriteLine(e + "\n" + statusCode);
                    return StatusCode(statusCode);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                return StatusCode(500);


            }
        }

        [HttpGet]
        [Authorize]
        [Route("/validate")]
        public async Task<IActionResult> IsSignedIn()
        {
            return StatusCode(200, new { message = "ok"});
        }

    private async Task<string> GetURL(string gameType, string endpoint)
    {
        try
        {
            Console.WriteLine(gameType);
            var urlResponse = await _httpClient.GetAsync($"http://registryservice:5000/registered/{gameType}/url");
            urlResponse.EnsureSuccessStatusCode();
            var url = await urlResponse.Content.ReadAsStringAsync();

            url = url?.Trim();

            if (string.IsNullOrEmpty(url)) return null!;

            var basePath = new Uri(url);
            var fullPath = new Uri(basePath, endpoint);
            return fullPath.ToString();
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine(e);
            return null!;
        }
    }

    [HttpGet]
    public async Task<IActionResult> Test()
    {
        return StatusCode(200);
    }

    private JsonObject ParseBodyAndAppend(string originalBody, string newKey, JsonDocument newData)
    {
        return ParseBodyAndAppend(originalBody, newKey, newData.RootElement.GetRawText());
    }

    private JsonObject ParseBodyAndAppend(string originalBody, string newKey, string newData)
    {
        try
        {
            var newBody = JsonNode.Parse(originalBody)?.AsObject() ?? new JsonObject();
            newBody[newKey] = JsonNode.Parse(newData);
            return newBody;
        }
        catch
        {
            return new JsonObject();
        }
    }

}

