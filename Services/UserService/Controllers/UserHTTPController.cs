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

[Route("/")]
[ApiController]
public class UserHTTPController : ControllerBase
{
    private readonly UserServiceDBContext _dbContext;

    private readonly IMapper _mapper;

    private readonly IConfiguration _config;

    private readonly MongoDBCRUDController _mongoDBCRUDController;

    private readonly RedisCRUDController _redisCRUDController;

    private readonly HttpClient _httpClient;

    public UserHTTPController(UserServiceDBContext dbContext, IMapper mapper, IConfiguration config, MongoDBCRUDController mongoDBCRUDController, HttpClient httpClient, RedisCRUDController redisCRUDController)
    {
        _dbContext = dbContext;
        _mapper = mapper;
        _config = config;
        _mongoDBCRUDController = mongoDBCRUDController;
        _httpClient = httpClient;
        _redisCRUDController = redisCRUDController;
    }

    [HttpPost]
    [Route("Register")]
    public async Task<IActionResult> SignUp([FromBody] RegisterDTO registerData)
    {
        try
        {
            if (_dbContext.Users.Any(u => u.Email == registerData.Email || u.Username == registerData.Username)) return StatusCode(409, "User exists with given Username or Email");
            if (!Regex.IsMatch(registerData.Email.Trim(), @"^[^@\s]+@(student\.)?neumont\.edu$", RegexOptions.IgnoreCase)) return StatusCode(422, "Email not part of the correct domain");
            if (!Regex.IsMatch(registerData.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).{8,}$")) return StatusCode(400, "Password does not meet requirements");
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
    [Route("Login")]
    public async Task<IActionResult> Login([FromBody] LoginDTO loginInfo)
    {
        if (String.IsNullOrEmpty(loginInfo.Username) && String.IsNullOrEmpty(loginInfo.Email)) return StatusCode(400, "Missing Username or Password");
        User? user;
        try
        {
            user = await _dbContext.Users.FirstOrDefaultAsync(u => (u.Username == loginInfo.Username || u.Email == loginInfo.Email) && u.Password == Utils.GetHashedString(loginInfo.Password));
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
        return StatusCode(200, _mongoDBCRUDController.GetEventsAsJson());
    }

    [HttpPost]
    [Authorize]
    [Route("/event-register/{eventId}")]
    public async Task<IActionResult> RegisterToEvent(string eventId)
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(400, "Invalid JWT");
        if (!_mongoDBCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        return _mongoDBCRUDController.AddUserToEvent(userId, eventId) ? StatusCode(200) : StatusCode(500);

    }

    [HttpPost]
    [Authorize]
    [Route("/bet/{eventId}/{gameId}")]
    public async Task<IActionResult> PlaceBet(string eventId, string gameId)
    {
        try
        {
            var userId = User.FindFirstValue("sub");
            if (!_mongoDBCRUDController.IsUserRegistered(userId!, gameId, eventId)) return StatusCode(403, "User Not Registered to Event Game is Part Of");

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
            var bet = await response.Content.ReadAsStringAsync();

            return _redisCRUDController.SaveBet(gameId, bet) ? StatusCode(200) : StatusCode(500);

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
    public async Task<IActionResult> Test()
    {
        IActionResult result = new StatusCodeResult(200);
        return await Task.FromResult(result);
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

