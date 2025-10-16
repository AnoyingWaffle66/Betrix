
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
        Console.WriteLine("Attemping Registration...");
        using StringContent postContent = new(JsonSerializer.Serialize(new { url = _config["SERVICE_URL"], serviceName = _config["SERVICE_NAME"], schemaEndpoint = _config["SCHEMA_ENDPOINT"], gameType = "PlacementGame" }), Encoding.UTF8, "application/json");
        HttpResponseMessage callResponse = await _client.PostAsync("http://registry-service:5000/register", postContent);
        try
        {
            callResponse.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException e)
        {
            if (e.StatusCode == System.Net.HttpStatusCode.Conflict) Console.WriteLine("Service already regstered under that name: check conflicts or wait for registries past TTL are cleared");
            Console.WriteLine("Failed to register");
            _registered = false;
            return;
        }
        catch
        {
            _registered = false;
            Console.WriteLine("Failed to register");
            _registered = false;
            return;
        }
        _registered = true;
        var response = await callResponse.Content.ReadAsStringAsync();
        Console.WriteLine("REGISTERED", response);
    }

    public async void SendHeartbeat(Object? info)
    {
        if (!_registered)
        {
            Console.WriteLine("Service not registed. REGISTERING");
            await Register();
            return;
        }
        Console.WriteLine("Sending Heartbeat...");
        using StringContent postContent = new(JsonSerializer.Serialize(new { serviceName = _config["SERVICE_NAME"] }), Encoding.UTF8, "application/json");
        HttpResponseMessage callResponse = await _client.PostAsync("http://registry-service:5000/heartbeat", postContent);
        try
        {
            callResponse.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            if (ex is HttpRequestException httpEx)
            {
                if (httpEx.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    Console.WriteLine("Error: Received not registered error. Attempting to register");
                    _registered = false;
                    await Register();

                }
            }

            Console.WriteLine("Failed to send heartbeat");
            _registered = false;
        }
        var response = await callResponse.Content.ReadAsStringAsync();
        Console.WriteLine("Heartbeat Sent", response);
    }

    public void Dispose()
    {
        _timer?.Dispose();
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Starting Registration and Heartbeat Cycle");
        _timer = new Timer(SendHeartbeat, null, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        return;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Ending Heartbeat");
        _timer?.Change(Timeout.Infinite, 0);
        return _compleatedTask;
    }
}
