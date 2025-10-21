namespace AdminService;

using System.Text.Json;
using MongoDB;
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
        _mongoDBClient = new MongoClient($"mongodb://{_config["MONGO_INITDB_ROOT_USERNAME"]}:{_config["MONGO_INITDB_ROOT_PASSWORD"]}@mongodb:{_config["MONGODB_PORT"]}/neubet?authSource=admin");
        _database = _mongoDBClient.GetDatabase("neubet");
        _events = _database.GetCollection<BsonDocument>("events");
        _games = _database.GetCollection<BsonDocument>("games");
    }

    public bool CreateEvent(JsonDocument doc)
    {
        return CreateEvent(doc.ToBsonDocument());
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

}
