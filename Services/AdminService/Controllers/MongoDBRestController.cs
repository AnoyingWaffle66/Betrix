namespace AdminService;

using MongoDB;
using MongoDB.Driver;

public class MongoDBRestController
{
    
    private MongoClient _mongoDBClient;

    public MongoDBRestController()
    {
        _mongoDBClient = new MongoClient("mongodb://localhost:27017/neubet");
    }

}
