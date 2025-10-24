namespace AdminService;

using Microsoft.VisualBasic;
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
            EndPoints = { "http://redis" },
            Password = config["REDIS_PASSWORD"]
        };

            _redisClient = ConnectionMultiplexer.Connect(connectionConf);
            _db = _redisClient.GetDatabase();

        }

}
