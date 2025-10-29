namespace AdminService;

using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.VisualBasic;
using MongoDB.Bson;
using NRedisStack;
using NRedisStack.RedisStackCommands;
using StackExchange.Redis;

public class RedisCRUDController
{
    private readonly ConnectionMultiplexer _redisClient;
    private readonly IDatabase _db;

    public RedisCRUDController(IConfiguration config)
    {
        ConfigurationOptions connectionConf = new ConfigurationOptions
        {
            EndPoints = { "redis:6379" },
            Password = config["REDIS_PASSWORD"]
        };

        _redisClient = ConnectionMultiplexer.Connect(connectionConf);
        _db = _redisClient.GetDatabase();

    }

    public bool CreateBetsData(string gameId, JsonObject gameData)
    {
        var entries = new HashEntry[]
        {
            new HashEntry("game-data", gameData.ToJsonString()),
            new HashEntry("bets-open", true),
        };

        try
        {
            _db.HashSet($"game:{gameId}", entries);
            return true;
        }
        catch
        {
            return false;
        }
    }
    public bool OpenBets(string gameId)
    {
        try
        {
            _db.HashSet($"game:{gameId}", "bets-open", true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool CloseBets(string gameId)
    {
        try
        {
            _db.HashSet($"game:{gameId}", "bets-open", false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public JsonArray GetBets(string gameId)
    {
        var bets = _db.ListRange($"game:{gameId}:bets", 0, -1);

        var betsString = bets
            .Where(v => !v.IsNullOrEmpty)
            .Select(v => v.ToString())
            .ToArray();
        string betsArray = "[" + string.Join(",", betsString) + "]";
        return JsonArray.Parse(betsArray)!.AsArray();
        //return string.IsNullOrEmpty(bets) ? new JsonObject() : JsonNode.Parse(bets!)!.AsObject();
    }

    public JsonObject GetGameData(string gameId)
    {
        var data = _db.HashGet($"game:{gameId}", "game-data");
        return string.IsNullOrEmpty(data) ? new JsonObject() : JsonNode.Parse(data!)!.AsObject();
    }

    public bool IsOpen(string gameId)
    {
        var betsOpen = _db.HashGet($"game:{gameId}", "bets-open");
        return betsOpen.IsNull ? false : (bool)betsOpen;
    }

    public bool DoesExist(string gameId)
    {
        return _db.KeyExists($"game:{gameId}");
    }

}
