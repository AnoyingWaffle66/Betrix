namespace UserService;

using System.Collections.ObjectModel;
using System.Linq.Expressions;
using System.Net.NetworkInformation;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.EntityFrameworkCore.Update.Internal;
using Microsoft.JSInterop;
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


    public List<JsonDocument> GetEventsAsJson(string userId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("users.user_id", userId);
        var projection = Builders<BsonDocument>.Projection.Include("event_id").Include("name").Include("description").Include("users").Exclude("_id");

        var bsonList = _events.Find(filter).Project(projection).ToList();
        var jsonList = new List<JsonDocument>();

        bsonList.ForEach(bsonObj =>
        {
            var eventId = bsonObj.GetValue("event_id", "").AsString;
            var name = bsonObj.GetValue("name", "").AsString;
            var description = bsonObj.GetValue("description", "").AsString;

            bool isRegistered = false;
            if (bsonObj.Contains("users") && bsonObj["users"].IsBsonArray)
            {
                foreach (var user in bsonObj["users"].AsBsonArray)
                {
                    if (user.AsBsonDocument["user_id"].AsString == userId)
                    {
                        isRegistered = true;
                        break;
                    }
                }
            }

            var jsonString = JsonSerializer.Serialize(new
            {
                eventId,
                name,
                description,
                isRegistered
            });

            jsonList.Add(JsonDocument.Parse(jsonString));
        });

        return jsonList;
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

    public List<JsonDocument> GetUserEventsAsJson(string userId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("users.user_id", userId);
        var projection = Builders<BsonDocument>.Projection.Include("event_id").Include("name").Include("description").Exclude("_id");

        var bsonList = _events.Find(filter).Project(projection).ToList();
        var jsonList = new List<JsonDocument>();

        bsonList.ForEach(bsonObj =>
        {
            jsonList.Add(JsonDocument.Parse(bsonObj.AsBsonDocument.ToJson()));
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

    public bool IsUserRegistered(string userId, string eventId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("users.user_id", userId));

        var data = _events.Find(filter).FirstOrDefault();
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

    public bool TakeBetMoney(string eventId, string userId, int bet)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("users.user_id", userId));
        var update = Builders<BsonDocument>.Update.Inc("users.$.balance", -1 * bet);

        var status = _events.UpdateOne(filter, update);
        return status.MatchedCount == 1 && status.ModifiedCount == 1;
    }

    public bool UserHasFunds(string eventId, string userId, int debit)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("users.user_id", userId));
        var projection = Builders<BsonDocument>.Projection.Include("users.$");

        var data = _events.Find(filter).Project(projection).FirstOrDefault();

        if (data == null) return false;

        try
        {
            var userArray = data["users"].AsBsonArray;
            if (userArray.Count == 0) return false;

            var userDoc = userArray[0].AsBsonDocument;
            if (!userDoc["user_id"].AsString.Equals(userId)) return false;
            var currentBalance = userDoc["balance"].AsInt32;

            return currentBalance >= debit;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }
    }

}
