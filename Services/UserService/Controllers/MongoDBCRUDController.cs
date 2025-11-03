namespace UserService;

using System.Collections.ObjectModel;
using System.Linq.Expressions;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using MongoDB;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Events;
using Org.BouncyCastle.Bcpg;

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
        _mongoDBClient = new MongoClient($"mongodb://{_config["MONGO_INITDB_ROOT_USERNAME"]}:{_config["MONGO_INITDB_ROOT_PASSWORD"]}@mongodb:{_config["MONGODB_PORT"]}/neubet?authSource=admin");
        _database = _mongoDBClient.GetDatabase("neubet");
        _events = _database.GetCollection<BsonDocument>("events");
        _games = _database.GetCollection<BsonDocument>("games");
    }

    public bool DoesEventExist(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        return _events.CountDocuments(filter) == 1;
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

    public List<BsonDocument> GetGamesForEventAsBson(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("games").Exclude("_id");

        return _events.Find(filter).Project(projection).ToList();
    }

    public List<JsonDocument> GetGamesForEventAsJson(string eventId)
    {
        List<BsonDocument> bsonList = GetGamesForEventAsBson(eventId);
        List<JsonDocument> jsonList = new List<JsonDocument>();

        bsonList.ForEach(bsonObj =>
        {
            jsonList.Add(JsonDocument.Parse(bsonObj.ToJson()));
        });

        return jsonList;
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

    public bool AddUserToEvent(string userId, string eventId)
    {
        var startingBalance = GetStartingBalance(eventId);
        if (startingBalance == -1) return false;

        var body = new BsonDocument()
        {
            ["user_id"] = userId,
            ["balance"] = startingBalance

        };
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Push("users", body);

        var result = _events.UpdateOne(filter, update);
        return result.MatchedCount == 1 && result.ModifiedCount == 1;
    }
    public bool IsUserRegistered(string userId, string gameId, string eventId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("games.game_id", gameId), filterBuilder.Eq("users.user_id", userId));

        var data = _events.Find(filter);
        return data != null;

    }

    public int GetStartingBalance(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("starting_balance");

        var data = _events.Find(filter).Project(projection).FirstOrDefault();

        if (data == null) return -1;

        try
        {
            return int.Parse(data["starting_balance"].ToString()!);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return -1;
        }


    }

}
