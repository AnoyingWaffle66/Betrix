
namespace PlacementGameService;

using System.Threading;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;

public class RegistryController : IHostedService, IDisposable
{
    private readonly HttpClient _client = new HttpClient();
    private bool _registered = false;
    private Timer? _timer;
    private Task _compleatedTask = Task.CompletedTask;
    private readonly IConfiguration _config;
    public RegistryController(IConfiguration config)
    {
        _config = config;

    }

    public async Task Register()
    {
        using StringContent postContent = new(JsonSerializer.Serialize(new { url = _config["SERVICE_URL"], serviceName = _config["SERVICE_NAME"], schemaEndpoint = _config["SCHEMA_ENDPOINT"], gameType = "PlacementGame" }), Encoding.UTF8, "application/json");
        HttpResponseMessage callResponse = await _client.PostAsync("http://registry-service:5000/register", postContent);
        try
        {
            callResponse.EnsureSuccessStatusCode();
            _registered = true;
        }
        catch
        {
            _registered = false;
            Console.WriteLine("Failed to register");
            return;
        }
        var response = await callResponse.Content.ReadAsStringAsync();
        Console.WriteLine("REGISTERED", response);
    }

    public async void SendHeartbeat(Object? info)
    {
        if (!_registered) await Register();
        using StringContent postContent = new(JsonSerializer.Serialize(new { serviceName = _config["SERVICE_NAME"] }), Encoding.UTF8, "application/json");
        HttpResponseMessage callResponse = await _client.PostAsync("http://registry-service:5000/heartbeat", postContent);
        try
        {
            callResponse.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException e)
        {
            if (e.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Console.WriteLine("Error: Received not registerd error. Attempting ot register");
                _registered = false;
                await Register();
                throw;
            }
        }
        catch
        {
            Console.WriteLine("Failed to send heartbeat");
            return;
        }
        var response = await callResponse.Content.ReadAsStringAsync();
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Regsitering");
        Console.WriteLine("Starting Heartbeat");
        _timer = new Timer(SendHeartbeat, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
        return _compleatedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Ending Heartbeat");
        _timer?.Change(Timeout.Infinite, 0);
        return _compleatedTask;
    }
}
