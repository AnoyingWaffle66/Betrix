namespace AdminService;

using System.Collections.ObjectModel;
using System.Linq.Expressions;
using System.Text.Json;
using System.Threading.Tasks;
using MongoDB;
using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Events;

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

    public DatabaseCRUDStatus CreateGame(BsonDocument gameData, string eventId, string gameId, string gameType)
    {

        var doc = new BsonDocument()
            {
                {"game_id", gameId},
                {"game_type", gameType},
                {"betting_open", false},
                {"game_data", gameData}
            };



        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Push("games", new BsonDocument { { "game_id", gameId }, { "game_type", gameType } });

        try
        {
            if (_events.Find(filter).FirstOrDefault() == null) return DatabaseCRUDStatus.NOTFOUND;

            _games.InsertOne(doc);
            var status = _events.UpdateOne(filter, update);
            Console.WriteLine($"Matched: {status.MatchedCount}, Modified: {status.ModifiedCount}");
            return DatabaseCRUDStatus.SUCCESS;

        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return DatabaseCRUDStatus.FAILURE;
        }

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

    public string GetGameTypeFromEventAndGameIDs(string eventId, string gameId)
    {
        var filterBuilder = Builders<BsonDocument>.Filter;
        var filter = filterBuilder.And(filterBuilder.Eq("event_id", eventId), filterBuilder.Eq("game_id", gameId));

        var projection = Builders<BsonDocument>.Projection.Include("game_type");
        return _events.Find(filter).Project(projection).ToString()!;
    }




}
