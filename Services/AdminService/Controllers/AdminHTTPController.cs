namespace AdminService;

using System.Configuration;
using System.Net.Http.Headers;
using System.Numerics;
using System.Security.Claims;
using System.ServiceModel.Channels;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.VisualBasic;
using MongoDB.Bson;
using MongoDB.Driver;

//TODO Fix Error Handling for upstream errors

[Route("/")]
[ApiController]
public class adminHTTPController : ControllerBase
{
    private readonly HttpClient _httpClient;
    private readonly UserDBContext _dbContext;
    private readonly MongoDBCRUDController _mongoCRUDController;
    private readonly RedisCRUDController _redisCRUDController;
    private readonly MessageProducer _messageProducer;
    private readonly IConfiguration _config;

    public adminHTTPController(UserDBContext dbContext, MongoDBCRUDController mongoCRUDCOntroller, RedisCRUDController redisCRUDController, MessageProducer messageProducer, IConfiguration config)
    {
        _httpClient = new HttpClient();
        _dbContext = dbContext;
        _mongoCRUDController = mongoCRUDCOntroller;
        _redisCRUDController = redisCRUDController;
        _messageProducer = messageProducer;
        _config = config;
    }


    /// <summary>
    /// Gets a list of all users of the system, ordered by last name descending
    /// </summary>
    /// <returns>ControllerBase.StatusCode with code 200, with a body contianing all active users</returns>
    [HttpGet]
    [Authorize(Roles ="admin")]
    [Route("/sys-users")]
    public async Task<IActionResult> GetUsers()
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        var users = _dbContext.Users.Where(u => u.IsActive == true).Select(u => new {u.UserId, u.Username, u.Email, u.FirstName, u.LastName, u.Role}).OrderByDescending(u => u.Role).ThenBy(u => u.LastName).ToList();
        return StatusCode(200, users);
    }

    /// <summary>
    /// Gets a list of all Admin user in the system ordered by last name descending.
    /// </summary>
    /// <returns>ControllerBase.StatusCode with code 200, with a body contianing all active admin users</returns>
    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/sys-admins")]
    public async Task<IActionResult> GetAdmins()
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        var admins = _dbContext.Users.Where(u => u.IsActive == true && u.Role == "admin").Select(u => new {u.UserId, u.Username, u.Email, u.FirstName, u.LastName, isEventAdmin = false }).OrderByDescending(u => u.LastName).ToList();
        return StatusCode(200, admins);
    }



    /// <summary>
    /// Changes the roll of the given user
    /// </summary>
    /// <param name="roleChangeData">DTO contianing whose roll to change, and which role to set the user to</param>
    /// <returns>ControllerBase.StatusCode with code 200 for successful change, 400 if the given roll is invalid, or 500 for internal issues</returns>
    [HttpPatch]
    [Authorize(Roles ="admin")]
    [Route("/change-role")]
    public async Task<IActionResult> ChangeStatus([FromBody] RoleChangeDTO roleChangeData)
    {
        if (roleChangeData.UserId == _config["OWNER_USER_ID"]) return StatusCode(403, "Cannot Demote Owner Account");
        if (!new List<string>(){"user", "admin"}.Contains(roleChangeData.Role)) return StatusCode(400, "Invalid role");
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == roleChangeData.UserId);
        if (user == null) return StatusCode(404, "User not Found");
        if (user.Role == roleChangeData.Role) return StatusCode(409, "User Already Specified Role");
        user.Role = roleChangeData.Role;
        return _dbContext.SaveChanges() == 1? StatusCode(200): StatusCode(500);

    }

    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/user-data/{eventId}/{userId}")]
    public async Task<ActionResult> GetUserEventData(string eventId, string userId)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401, "Admin not Admin for given event");
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return StatusCode(404, "User Not Found");
        var userBalacne = _mongoCRUDController.GetUserBalance(eventId, userId);
        if (userBalacne == -1) return StatusCode(404, "User Not In Game");
        var returnData =
        new {
            firstName = user.FirstName,
            lastName = user.LastName,
            username = user.Username,
            user_id = user.UserId,
            balance = userBalacne
        };

        return StatusCode(200, returnData);

    }

    [HttpPatch]
    [Authorize(Roles ="admin")]
    [Route("/update-balance/{eventId}")]
    public async Task<IActionResult> UpdateUSerBalance(string eventId, [FromBody] BalanceChangeDTO balanceChangeData)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401, "Admin not Admin for given event");
        if ((_mongoCRUDController.GetUserBalance(eventId, balanceChangeData.UserId) + balanceChangeData.BalanceChangeAmount) < 0) return StatusCode(401, "Amount would put account in the negatives");
        var success = _mongoCRUDController.UpdateUserBalance(eventId, balanceChangeData.UserId, balanceChangeData.BalanceChangeAmount);
        return success? StatusCode(200) : StatusCode(500);
    }

    [HttpPatch]
    [Authorize(Roles = "admin")]
    [Route("/add-admin/{eventId}/{newAdminId}")]
    public async Task<IActionResult> AddAdminToEvent(string eventId, string newAdminId)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401, "Admin not Admin for given event");
        if (!_dbContext.Users.Any(u => u.UserId == newAdminId && u.Role == "admin")) return StatusCode(404, "Admin not found with givenID");
        var success = _mongoCRUDController.AddAdmintoEvent(eventId, newAdminId);
        return success ? StatusCode(200) : StatusCode(500);
    }

    /// <summary>
    /// Gets the POST endpoint shcema matching the endpoint given for the requested game type
    /// </summary>
    /// <param name="endpoint">Endpoint to Find</param>
    /// <param name="gameType">Game Type to find the game of</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [HttpGet]
    [Route("/schema/{endpoint}/{gameType}")]
    public async Task<IActionResult> GetEndpointSchema(string endpoint, string gameType)
    {
        return await GetPostSchema(gameType, endpoint);
    }

    [HttpGet]
    [Route("/my-events")]
    [Authorize(Roles = "admin")]
    public async Task<IActionResult> GetAdminEvents()
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) StatusCode(401);
        var eventsData = _mongoCRUDController.GetAdminEvents(adminId!);

        eventsData.ForEach(e =>
        {
            var adminIds = e["admins"]!.DeepClone().AsArray();
            var adminIdsStrings = new List<string>();
            foreach (var adminIdstr in adminIds)
            {
                adminIdsStrings.Add(adminIdstr!.AsValue().ToString());
            }

            var admins = _dbContext.Users.Where(a => adminIdsStrings.Contains(a.UserId)).ToList();
            var adminsInfo = new List<JsonObject>();

            admins.ForEach(admin =>
            {
                adminsInfo.Add(new JsonObject()
                {
                    {"admin_id", admin.UserId},
                    {"name", admin.FirstName + " " + admin.LastName}

                });
            });
            e["admins"]!.ReplaceWith(adminsInfo);

        });

        return StatusCode(200, eventsData);

    }

    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/my-event-data/{eventId}")]
    public async Task<IActionResult> GetUserEventData(string eventId)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        if (!_mongoCRUDController.DoesEventExist(eventId)) return StatusCode(404);
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401);
        var data = _mongoCRUDController.GetAdminEventData(adminId, eventId);

        var usersData = data["users"]!.AsArray();
        var userIds = new List<string>();
        foreach (var user in usersData)
        {
            userIds.Add(user!.AsObject()["user_id"]!.AsValue().ToString());
        }

        var users = _dbContext.Users.Where(u => userIds.Contains(u.UserId));
        var usersInfo = new List<JsonObject>();

        foreach (var user in users)
        {
            var userBalance = data["users"]!.AsArray().FirstOrDefault(u => u!.AsObject()["user_id"]!.AsValue().ToString() == user.UserId)!["balance"]!.DeepClone();
            usersInfo.Add(new JsonObject()
            {
                {"user_id", user.UserId},
                {"name", user.FirstName + " " + user.LastName},
                {"balance", userBalance}
            });
        }

        usersInfo = usersInfo.OrderByDescending(u => int.Parse(u["balance"]!.AsValue().ToString())).ToList();

        data["users"]!.ReplaceWith(usersInfo);

        return StatusCode(200, data);
    }



    /// <summary>
    /// Creates a new Event for the admin who created the event
    /// </summary>
    /// <param name="newEventData">DTO representing the required data for creating a new event</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [HttpPost]
    [Authorize(Roles = "admin")]
    [Route("/create-event")]
    public async Task<IActionResult> CreateEvent([FromBody] NewEventDTO newEventData)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(400);
        Guid eventId = Guid.NewGuid();
        var doc = new BsonDocument()
        {
            {"event_id", eventId.ToString()},
            {"name", newEventData.EventName},
            {"description", newEventData.EventDescription},
            {"starting_balance", newEventData.StartingBalance},
            {"admins", new BsonArray{ adminId} },
            {"games", new BsonArray{ } },
            {"users",new BsonArray{ } },
            {"open", true}
        };

        return _mongoCRUDController.CreateEvent(doc) ? StatusCode(201, new { newEventID = eventId }) : StatusCode(500, new { error = "Error Inserting New Documetn into Database" });
    }

    [HttpPatch]
    [Authorize(Roles = "admin")]
    [Route("/close-event/{eventId}")]
    public async Task<IActionResult> CloseEvent(string eventId)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(401);
        if (!_mongoCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401, "Admin not Admin for Event");
        if (!_mongoCRUDController.IsEventOpen(eventId)) return StatusCode(409, "Event already Closed");
        return _mongoCRUDController.CloseEvent(eventId) ? StatusCode(200) : StatusCode(500);
    }

    /// <summary>
    /// Gets a list of all events in the system
    /// </summary>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [HttpGet]
    [Route("/events")]
    public async Task<IActionResult> GetEvents()
    {
        var events = _mongoCRUDController.GetEventsAsJson();
        return StatusCode(200, events);
    }

    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/event-admins/{eventId}")]
    public async Task<IActionResult> GetEventAdmins(string eventId)
    {
        if (!_mongoCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event not found");
        return StatusCode(200, _mongoCRUDController.GetEventAdmins(eventId));
    }


    /// <summary>
    /// Creates a Game of Game Type registerd to the Event with Event ID
    /// </summary>
    /// <param name="gameType">The type of the Game to be created</param>
    /// <param name="eventId">The event to add the game to</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [HttpPost]
    [Authorize(Roles = "admin")]
    [Route("/create-game/{eventId}/{gameType}")]
    public async Task<IActionResult> CreateGame(string eventId, string gameType)
    {
        try
        {

            if (!_mongoCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
            if (!_mongoCRUDController.IsEventOpen(eventId)) return StatusCode(409, "Event Closed");

            var fullPath = await GetURL(gameType, "/create-game");
            Console.WriteLine(fullPath.ToString());

            var reqBody = new StreamContent(Request.Body);

            if (!string.IsNullOrEmpty(Request.ContentType)) reqBody.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType);
            var reqBodyString = await new StreamReader(reqBody.ReadAsStream()).ReadToEndAsync();
            var bodyJson = JsonNode.Parse(reqBodyString)!.AsObject();


            bodyJson.Remove("name", out var gameName);
            bodyJson.Remove("description", out var gameDescription);
            bodyJson.Remove("rules", out var gameRules);

            if (gameName == null || gameDescription == null || gameRules == null) return StatusCode(400);

            if (!string.IsNullOrEmpty(Request.ContentType)) reqBody.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType);

            var bodyContext = new StringContent(bodyJson!.ToString(), Encoding.UTF8, "application/json");

            var gameDataResponse = await _httpClient.PostAsync(fullPath, bodyContext);
            gameDataResponse.EnsureSuccessStatusCode();
            var gameData = await gameDataResponse.Content.ReadAsStringAsync();

            var gameDataBson = BsonDocument.Parse(gameData);

            var gameId = Guid.NewGuid().ToString();

            return _mongoCRUDController.CreateGame(gameDataBson, eventId, gameId, gameType, gameName.ToString(), gameDescription.ToString(), gameRules.ToString()) ? StatusCode(201, new { newGameId = gameId }) : StatusCode(500);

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

    [Authorize(Roles="admin")]
    [HttpDelete]
    [Route("/delete-game/{eventId}/{gameId}")]
    public async Task<IActionResult> DeleteGame(string eventId, string gameId)
    {
        if (_redisCRUDController.IsOpen(gameId)) return StatusCode(409, "Cannot Close Game Open To Bets");
        if (!_mongoCRUDController.IsGameInEvent(eventId, gameId)) return StatusCode(404, "Game Not In Event");
        return _mongoCRUDController.DeleteGameFromEvent(eventId, gameId)? StatusCode(200) : StatusCode(500);
    }

    [Authorize(Roles="admin")]
    [HttpDelete]
    [Route("/delete-user/{userId}")]
    public async Task<IActionResult> DeletUser(string userId)
    {
        if (userId == _config["OWNER_USER_ID"]) return StatusCode(403, "Cannot Demote Owner Account");
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null) return StatusCode(404, "User not found with that ID");
        if (!user.IsActive) return StatusCode(409);
        user.IsActive = false;
        var mongoStatus = _mongoCRUDController.RemoveUserFromAllGames(userId);
        var userStatus = _dbContext.SaveChanges();
        return StatusCode(200);

    }

    /// Opens a betting period for a specific game on a specific event
    /// </summary>
    /// <param name="eventId">Guid ID for the event the game is part of</param>
    /// <param name="gameId">Id for the specific game instance to start</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [Authorize(Roles = "admin")]
    [HttpPost]
    [Route("/open-bets/{eventId}/{gameId}")]
    public async Task<IActionResult> OpenBets(string eventId, string gameId)
    {
        try
        {
            var gameType = _mongoCRUDController.GetGameTypeFromEventAndGameIDs(eventId, gameId);
            if (gameType == null) return StatusCode(404, "Event or Game not found");

            var gameInstancData = _mongoCRUDController.GetGameDataById(gameId);

            if (_redisCRUDController.DoesExist(gameId))
            {
                if (_redisCRUDController.IsOpen(gameId))
                {
                    return StatusCode(409, "Game Already Open To Bets");
                }
                else
                {
                    return _redisCRUDController.OpenBets(gameId) ? StatusCode(200) : StatusCode(500);
                }
            }

            var fullPath = await GetURL(gameType, "/open-bets");
            if (fullPath == null) return StatusCode(404, "Game Type Not Found");

            var reqBody = new StreamContent(Request.Body);

            if (!string.IsNullOrEmpty(Request.ContentType)) reqBody.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType);
            var reqBodyJson = await new StreamReader(reqBody.ReadAsStream()).ReadToEndAsync();

            var body = ParseBodyAndAppend(reqBodyJson, "gameData", gameInstancData.RootElement.GetRawText());

            var bodyContext = new StringContent(body.ToString(), Encoding.UTF8, "application/json");

            var gameDataResponse = await _httpClient.PostAsync(fullPath, bodyContext);
            gameDataResponse.EnsureSuccessStatusCode();
            var content = await gameDataResponse.Content.ReadAsStringAsync();
            var resData = JsonNode.Parse(content)!.AsObject();
            var gameData = resData["gameData"]!.DeepClone().AsObject();
            var betStatusInfo = resData.ContainsKey("betStatusInfo")? resData["betStatusInfo"]!.DeepClone().ToString() : "";

            if (!_redisCRUDController.CreateBetsData(gameId, gameData)) return StatusCode(500);
            return _mongoCRUDController.OpenBets(eventId, gameId, betStatusInfo) ? StatusCode(200) : StatusCode(500);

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

    /// <summary>
    /// Closes the Betting period for a given game
    /// </summary>
    /// <param name="gameId">Id of the game to close</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [Authorize(Roles = "admin")]
    [HttpPost]
    [Route("/close-bets/{eventId}/{gameId}")]
    public async Task<IActionResult> CloseBets(string eventId, string gameId)
    {
        if (!_redisCRUDController.DoesExist(gameId)) return StatusCode(404, "No Open Bets Data Exists For Given Game");
        if (!_redisCRUDController.CloseBets(gameId)) StatusCode(500);
        return _mongoCRUDController.CloseBets(eventId, gameId)? StatusCode(200) : StatusCode(500);
    }

    /// <summary>
    /// Closes the bets for a given game and triggers payouts
    /// </summary>
    /// <param name="gameId">ID for the game to trigger payout for</param>
    /// <returns></returns>
    [Authorize(Roles = "admin")]
    [HttpPost]
    [Route("/payout/{eventId}/{gameId}")]
    public async Task<IActionResult> BeginPayout(string eventId, string gameId)
    {
        try
        {
            var gameType = _mongoCRUDController.GetGameTypeFromEventAndGameIDs(eventId, gameId);
            if (gameType == null) return StatusCode(404, "Event or Game not found");

            var bets = _redisCRUDController.GetBets(gameId);
            var betsData = _redisCRUDController.GetGameData(gameId);

            var gameData = _mongoCRUDController.GetGameDataById(gameId);

            var reqBodyJson = await getHTTPReqBody(Request);

            var validateData = ParseBodyAndAppend(reqBodyJson, "gameData", gameData);

            var fullPath = await GetURL(gameType, "/verify-payout");
            if (fullPath == null) return StatusCode(404, "Game Type Not Found");

            var body = ParseBodyAndAppend(reqBodyJson, "gameData", gameData.RootElement.GetRawText());
            body["gameBetsData"] = betsData;

            var bodyContext = new StringContent(body.ToString(), Encoding.UTF8, "application/json");

            var gameDataResponse = await _httpClient.PostAsync(fullPath, bodyContext);
            gameDataResponse.EnsureSuccessStatusCode();

            var message = new JsonObject()
            {
                ["eventId"] = eventId,
                ["gameType"] = gameType,
                ["gameId"] = gameId,
                ["bets"] = bets,
                ["gameData"] = JsonNode.Parse(gameData.RootElement.GetRawText()),
                ["gameBetsData"] = betsData.DeepClone(),
                ["gameResults"] = JsonNode.Parse(reqBodyJson)
            };
            return _messageProducer.SendPayoutData(message) ? StatusCode(202) : StatusCode(500);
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


    /// <summary>
    /// Gets a list of all available game types from the registration service
    /// </summary>
    /// <returns>Status Code 200 + list of game types</returns>
    [Authorize(Roles = "admin")]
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

    /// <summary>
    /// Gets all Game IDs for a given event
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    [HttpGet]
    [Route("/games/{eventId}")]
    public async Task<IActionResult> GetGameForEvent(string eventId)
    {
        var games = _mongoCRUDController.GetGamesForEventAsJson(eventId);
        return StatusCode(200, games);
    }

    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/game/{eventId}/{gameId}")]
    public async Task<IActionResult> GetGameData(string eventId, string gameId)
    {
        var adminId = User.FindFirstValue("sub");
        if (adminId == null) return StatusCode(400, "Invalid JWT");
        if (!_mongoCRUDController.DoesEventExist(eventId)) return StatusCode(404, "Event Not Found");
        if (!_mongoCRUDController.IsAdminForEvent(eventId, adminId)) return StatusCode(401);
        if (!_mongoCRUDController.IsGameInEvent(eventId, gameId)) return StatusCode(404);
        var data = _mongoCRUDController.GetAdminGameDataById(eventId, gameId);
        return StatusCode(200, data);
    }

    /// <summary>
    /// Gets the Schema for the POST body schema for the given endpoint
    /// </summary>
    /// <param name="gameType">The Game to be requested</param>
    /// <param name="path">The Specific Endpont to get the schema for</param>
    /// <returns>Status Code and message accurate the outcome of the request</returns>
    private async Task<IActionResult> GetPostSchema(string gameType, string endpoint)
    {
        if (endpoint == "close-bets") return StatusCode(200, JsonNode.Parse("[]")!.AsArray());
        try
        {
            var fullPath = await GetURL(gameType, "/schema/" + endpoint);
            var schemaResponse = await _httpClient.GetAsync(fullPath);

            schemaResponse.EnsureSuccessStatusCode();
            var schema = JsonNode.Parse(await schemaResponse.Content.ReadAsStringAsync())!.AsArray();

            if (endpoint.Equals("create-game"))
            {
                schema.Add(new JsonObject() { { "displayName", "Name" }, { "field", "name" }, { "type", "string" }, { "required", true } });
                schema.Add(new JsonObject() { { "displayName", "Description" }, { "field", "description" }, { "type", "string" }, { "required", true } });
                schema.Add(new JsonObject() { { "displayName", "Rules" }, { "field", "rules" }, { "type", "string" }, { "required", true } });
            }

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

    [HttpGet]
    [Authorize(Roles = "admin")]
    [Route("/validate")]
    public async Task<IActionResult> Validate()
    {
        var userId = User.FindFirstValue("sub");
        if (userId == null) return StatusCode(401);
        var user = _dbContext.Users.FirstOrDefault(u => u.UserId == userId);
        if (user == null || user.Role == "user") return StatusCode (401);
        return StatusCode(200, new { message = "OK" });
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

    public async Task<string> getHTTPReqBody(HttpRequest Request)
    {
        var reqBodyContent = new StreamContent(Request.Body);

        if (!string.IsNullOrEmpty(Request.ContentType)) reqBodyContent.Headers.ContentType = MediaTypeHeaderValue.Parse(Request.ContentType);
        return await new StreamReader(reqBodyContent.ReadAsStream()).ReadToEndAsync();


    }
}
