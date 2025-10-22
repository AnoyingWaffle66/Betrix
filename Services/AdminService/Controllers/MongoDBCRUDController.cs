namespace AdminService;

using System.Collections.ObjectModel;
using System.Linq.Expressions;
using System.Text.Json;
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
        return _events.Find(new BsonDocument()).ToList();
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

        return _events.Find(filter).ToBsonDocument();
    }

    public bool CreateGame(BsonDocument gameInfo, string eventId, string gameId, string gameType)
    {
        bool success = false;

        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var update = Builders<BsonDocument>.Update.Push("games", gameId);

        try
        {
            _games.InsertOne(gameInfo);
            _events.UpdateOne(filter, update);
            success = true;

        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            success = false;
        }

        return success;

    }
    
    public List<BsonDocument> GetGamesForEventAsBson(string eventId)
    {
        var filter = Builders<BsonDocument>.Filter.Eq("event_id", eventId);
        var projection = Builders<BsonDocument>.Projection.Include("games");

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




}
