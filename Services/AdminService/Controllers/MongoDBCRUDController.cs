namespace AdminService;

using System.Text.Json;
using System.Text.Json.Nodes;
using MongoDB.Bson;
using MongoDB.Driver;

public class MongoDBCRUDController
{

    private readonly MongoClient _mongoDBClient;
    private readonly IMongoDatabase _database;
    private readonly IMongoCollection<BsonDocument> _events;
    private readonly IMongoCollection<BsonDocument> _games;
    private readonly IConfiguration _config;

    public MongoDBCRUDController(IConfiguration config)
    {
        _config = config;
        _mongoDBClient = new MongoClient($"mongodb://{_config["MONGO_INITDB_ROOT_USERNAME"]}:{_config["MONGO_INITDB_ROOT_PASSWORD"]}@mongodb:{_config["MONGODB_PORT"]}/betrix?authSource=admin");
        _database = _mongoDBClient.GetDatabase("betrix");
        _events = _database.GetCollection<BsonDocument>("events");
        _games = _database.GetCollection<BsonDocument>("games");
    }

    public bool CreateEvent(JsonDocument doc)
    {
        return CreateEvent(doc.ToBsonDocument());
    }

    public bool CreateEvent(BsonDocument doc)
    {
        bool success = false;
        try
        {
            _events.InsertOne(doc);
            success = true;
        }
        catch (Exception e)
        {
            Console.WriteLine($"Error Inserting Doc:\n{doc}");
            Console.WriteLine(e);
        }
        return success;
    }

    public bool IsAdminForEvent(string eventId, string adminId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("admins", adminId));

        var data = _events.Find(filter).FirstOrDefault();
        return data != null;

    }

    public bool AddAdmintoEvent(string eventId, string newAdminId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Push("admins", newAdminId);

        var status = _events.UpdateOne(filter, update);

        return (status.MatchedCount == 1 && status.ModifiedCount == 1);
    }

    public JsonArray GetEventAdmins(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("admins");

        var admins = _events.Find(filter).Project(projection).FirstOrDefault();
        return (admins != null) ? JsonNode.Parse(admins.ToJson())!.AsObject()["admins"]!.AsArray() : null!;
    }

    public List<JsonObject> GetAdminEvents(string adminId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("admins", adminId), filterBuilder.Eq("open", true));
        var projection = Builders<BsonDocument>.Projection
                                                    .Include("name")
                                                    .Include("event_id")
                                                    .Include("description")
                                                    .Include("admins")
                                                    .Exclude("_id");
        var bsonList = _events.Find(filter).Project(projection).ToList();
        var jsonList = new List<JsonObject>();

        bsonList.ForEach(bsonObj =>
        {
            jsonList.Add(JsonNode.Parse(bsonObj.AsBsonDocument.ToJson())!.AsObject());
        });

        return jsonList;

    }

    public JsonObject GetAdminEventData(string adminId, string eventId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("admins", adminId), filterBuilder.Eq("event_id", eventId));
        var projection = Builders<BsonDocument>.Projection
                                                    .Include("name")
                                                    .Include("event_id")
                                                    .Include("description")
                                                    .Include("starting_balance")
                                                    .Include("users")
                                                    .Exclude("_id");

        var bsonData = _events.Find(filter).Project(projection).FirstOrDefault();
        if (bsonData == null) return null!;

        var data = new
        {
            evant_id = bsonData["event_id"].AsString,
            event_name = bsonData["name"].AsString,
            event_description = bsonData["description"],
            starting_balance = bsonData["starting_balance"].AsInt32,
            users = bsonData["users"]

        };


        return JsonNode.Parse(data.ToJson())!.AsObject();

    }

    public bool DoesEventExist(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        return _events.Find(filter) != null;
    }

    public bool CloseEvent(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Set("open", false);
        var results = _events.UpdateOne(filter, update);
        return (results.MatchedCount == 0 || results.ModifiedCount == 0) ? false : true;
    }

    public bool IsEventOpen(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("open").Exclude("_id");
        var result = _events.Find(filter).Project(projection).FirstOrDefault();
        if (result != null && result.Contains("open"))
        {
            return result["open"].AsBoolean;
        }
        return false;
    }

    public List<BsonDocument> GetEventsAsBson()
    {
        var projection = Builders<BsonDocument>.Projection.Include("event_id").Include("name").Include("description").Include("game_type").Include("games");
        return _events.Find(new BsonDocument()).Project(projection).ToList();
    }
    public List<JsonDocument> GetEventsAsJson()
    {
        List<BsonDocument> bsonList = GetEventsAsBson();
        List<JsonDocument> jsonList = new List<JsonDocument>();

        bsonList.ForEach(bsonObj =>
        {
            jsonList.Add(JsonDocument.Parse(bsonObj.ToJson()));
        });

        return jsonList;
    }

    public JsonDocument GetEventAsJson(string eventId)
    {
        return JsonDocument.Parse(GetEventAsBson(eventId).ToJson());
    }

    public BsonDocument GetEventAsBson(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var Projection = Builders<BsonDocument>.Projection.Include("event_id").Exclude("_id");

        return _events.Find(filter).ToBsonDocument();
    }

    public bool CreateGame(BsonDocument gameData, string eventId, string gameId, string gameType, string name, string description, string rules)
    {

        var gameDoc = new BsonDocument()
            {
                {"game_id", gameId},
                {"game_type", gameType},
                {"game_data", gameData},
                {"bet_status_info", "Betting is currently Closed"}
            };

        var eventDoc = new BsonDocument()
        {
            { "game_id", gameId },
            { "game_type", gameType },
            { "game_name", name },
            { "game_description", description },
            { "game_rules", rules},
            { "state", "closed"}
        };

        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Push("games", eventDoc);

        try
        {
            var status = _events.UpdateOne(filter, update);
            if (status.MatchedCount == 0 && status.ModifiedCount == 0) return false;
            _games.InsertOne(gameDoc);
            return true;

        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }

    }

    public bool DeleteGameFromEvent(string eventId, string gameId)
    {
        var eventFilter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.PullFilter("games", Builders<BsonDocument>.Filter.Eq("game_id", gameId));

        var gameFilter = Builders<BsonDocument>.Filter.Eq("game_id", gameId);

        var eventStatus = _events.UpdateOne(eventFilter, update);
        var gameStatus = _games.DeleteOne(gameFilter);


        return eventStatus.MatchedCount == 1 && eventStatus.ModifiedCount == 1 && gameStatus.DeletedCount == 1;

    }
    public int GetUserBalance(string eventId, string userId)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Builders<BsonDocument>.Filter.Eq("event_id", eventId),
            Builders<BsonDocument>.Filter.ElemMatch(
                "users",
                Builders<BsonDocument>.Filter.Eq("user_id", userId)
            )
        );

        var projection = Builders<BsonDocument>.Projection
            .ElemMatch<BsonDocument>(
                "users",
                Builders<BsonDocument>.Filter.Eq("user_id", userId)
            )
            .Exclude("_id");

        var result = _events.Find(filter).Project(projection).FirstOrDefault();

        if (result == null || !result.Contains("users"))
            return -1;

        var usersArray = result["users"].AsBsonArray;
        if (usersArray.Count == 0)
            return -1;

        var userDoc = usersArray[0].AsBsonDocument;

        if (!userDoc.Contains("balance"))
            return -1;

        return userDoc["balance"].AsInt32;
    }

    public bool UpdateUserBalance(string eventId, string userId, int balanceUpdateAmount)
    {
        var filter = Builders<BsonDocument>.Filter.And(
            Builders<BsonDocument>.Filter.Eq("event_id", eventId),
            Builders<BsonDocument>.Filter.ElemMatch<BsonDocument>("users",
                Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Eq("user_id", userId),
                    Builders<BsonDocument>.Filter.Gte("balance", -balanceUpdateAmount)
                )
            )
        );

        var update = Builders<BsonDocument>.Update
            .Inc("users.$.balance", balanceUpdateAmount);

        var result = _events.UpdateOne(filter, update);

        return result.ModifiedCount > 0;
    }

    public bool RemoveUserFromAllGames(string userId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("users.user_id", userId);
        var update = Builders<BsonDocument>.Update.PullFilter("users", Builders<BsonDocument>.Filter.Eq("user_id", userId));

        var status = _events.UpdateMany(filter, update);

        return (status.IsAcknowledged && status.MatchedCount > 0 && status.ModifiedCount == status.MatchedCount) || CountUserEvents(userId) == 0;
    }

    public int CountUserEvents(string userId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("users.user_id", userId);
        var count = _events.CountDocuments(filter);

        return (int)count;

    }

    public BsonDocument GetGamesForEventAsBson(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("games").Exclude("_id");

        return _events.Find(filter).Project(projection).FirstOrDefault();
    }

    public List<JsonDocument> GetGamesForEventAsJson(string eventId)
    {
        var bsonDoc = GetGamesForEventAsBson(eventId);
        if (bsonDoc == null) return null!;
        List<JsonDocument> jsonList = new List<JsonDocument>();

        if (bsonDoc != null && bsonDoc.Contains("games") && bsonDoc["games"].IsBsonArray)
        {
            foreach (var bsonObj in bsonDoc["games"].AsBsonArray)
            {
                jsonList.Add(JsonDocument.Parse(bsonObj.AsBsonDocument.ToJson()));
            }
        }
        return jsonList;
    }

    public bool IsGameInEvent(string eventId, string gameId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId));

        var data = _events.Find(filter).FirstOrDefault();
        return data != null;
    }

    public JsonDocument GetGameDataById(string gameId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("game_id", gameId);
        var projection = Builders<BsonDocument>.Projection.Include("game_data.$");
        var data = _games.Find(filter).Project(projection).FirstOrDefault();

        if (data != null && data.Contains("game_data"))
        {
            var gameData = data.GetValue("game_data");
            if (gameData.IsBsonDocument)
            {
                return JsonDocument.Parse(gameData.AsBsonDocument.ToJson());

            }
            return JsonDocument.Parse(gameData.ToJson());
        }
        return null!;

    }

    public JsonDocument GetAdminGameDataById(string eventId, string gameId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId));
        var projection = Builders<BsonDocument>.Projection.Include("games").Exclude("_id");

        var data = _events.Find(filter).Project(projection).FirstOrDefault();
        if (data != null && data.Contains("games"))
        {
            var gameData = data.GetValue("games").AsBsonArray.First().AsBsonDocument;
            return JsonDocument.Parse(gameData.ToJson());
        }
        return null!;

    }

    public string GetGameTypeFromEventAndGameIDs(string eventId, string gameId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId));

        var projection = Builders<BsonDocument>.Projection.Include("games.$");
        var data = _events.Find(filter).Project(projection).FirstOrDefault()!;

        if (data == null) return null!;

        var gamesArray = data["games"].AsBsonArray;
        if (gamesArray.Count() == 0) return null!;

        return gamesArray[0].AsBsonDocument.GetValue("game_type").AsString;

    }

    public string GetGameBetStatusInfo(string gameId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("game_id", gameId);
        var projection = Builders<BsonDocument>.Projection.Include("bet_status_info").Exclude("_id");

        var res = _games.Find(filter).Project(projection).FirstOrDefault();
        if (res == null) return "";
        return res.GetValue(0).AsString;
    }

    public bool OpenBets(string eventId, string gameId, string betStatusInfo)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var eventFilter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId));
        var eventUpdate = Builders<BsonDocument>.Update.Set("games.$.state", "open");

        var gameFilter = Builders<BsonDocument>.Filter.Eq("game_id", gameId);
        var gameUpdate = Builders<BsonDocument>.Update.Set("bet_status_info", betStatusInfo);

        var eventStatus = _events.UpdateOne(eventFilter, eventUpdate);
        var gameStatus = _games.UpdateOne(gameFilter, gameUpdate);

        return eventStatus.MatchedCount == 1 && eventStatus.ModifiedCount == 1 && gameStatus.MatchedCount == 1 && gameStatus.ModifiedCount == 1;
    }

    public bool CloseBets(string eventId, string gameId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var eventFilter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId));
        var eventUpdate = Builders<BsonDocument>.Update.Set("games.$.state", "paused");

        var gameFilter = Builders<BsonDocument>.Filter.Eq("game_id", gameId);
        var gameUpdate = Builders<BsonDocument>.Update.Set("bet_status_info", "Betting Is Currently Closed");

        var eventStatus = _events.UpdateOne(eventFilter, eventUpdate);
        var gameStatus = _games.UpdateOne(gameFilter, gameUpdate);

        return eventStatus.MatchedCount == 1 && eventStatus.ModifiedCount == 1 && gameStatus.MatchedCount == 1 && gameStatus.ModifiedCount == 1;

    }


}
