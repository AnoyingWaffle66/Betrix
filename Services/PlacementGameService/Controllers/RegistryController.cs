namespace PlacementGameService;

using System.Threading;
using System.Net.Http;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;

public class RegistryController : IHostedService, IDisposable
{
    private readonly HttpClient _client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    private bool _registered = false;
    private PeriodicTimer? _timer;
    private readonly IConfiguration _config;
    private int registerAttempts = 0;
    private static readonly Uri RegisterUri = new("http://registryservice:5000/register");
    private static readonly Uri HeartbeatUri = new("http://registryservice:5000/heartbeat");

    public RegistryController(IConfiguration config)
    {
        _config = config;
    }

    public async Task Register()
    {
        Console.WriteLine("Attempting Registration...");

        using StringContent postContent = new(
            JsonSerializer.Serialize(new
            {
                url = _config["SERVICE_URL"],
                serviceName = _config["SERVICE_NAME"],
                gameType = "PlacementGame"
            }),
            Encoding.UTF8,
            "application/json");

        HttpResponseMessage callResponse;
        try
        {
            callResponse = await _client.PostAsync(RegisterUri, postContent);
        }
        catch (Exception ex)
        {
            _registered = false;
            registerAttempts++;
            Console.WriteLine($"Failed to register: {ex.Message}");
            if (registerAttempts >= 10)
            {
                Console.WriteLine("Too many registration attempts: Shutting Down...");
                Environment.Exit(1);
            }
            return;
        }

        // A prior instance may still hold the name until TTL expires. Take over with heartbeats.
        if (callResponse.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            Console.WriteLine("Service name already registered; renewing via heartbeat.");
            _registered = true;
            registerAttempts = 0;
            return;
        }

        if (!callResponse.IsSuccessStatusCode)
        {
            _registered = false;
            registerAttempts++;
            Console.WriteLine($"Failed to register: HTTP {(int)callResponse.StatusCode}");
            if (registerAttempts >= 10)
            {
                Console.WriteLine("Too many registration attempts: Shutting Down...");
                Environment.Exit(1);
            }
            return;
        }

        registerAttempts = 0;
        _registered = true;
        var response = await callResponse.Content.ReadAsStringAsync();
        Console.WriteLine("REGISTERED: " + response);
    }

    public async Task SendHeartbeat()
    {
        if (!_registered)
        {
            Console.WriteLine("Service not registered. REGISTERING");
            await Register();
            return;
        }

        using StringContent postContent = new(
            JsonSerializer.Serialize(new { serviceName = _config["SERVICE_NAME"] }),
            Encoding.UTF8,
            "application/json");

        try
        {
            var callResponse = await _client.PostAsync(HeartbeatUri, postContent);

            if (callResponse.StatusCode == System.Net.HttpStatusCode.BadRequest ||
                callResponse.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Console.WriteLine("Heartbeat rejected; re-registering.");
                _registered = false;
                await Register();
                return;
            }

            callResponse.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Failed to send heartbeat. HTTP error: {ex.StatusCode}");
            _registered = false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error during heartbeat: {ex.Message}");
            _registered = false;
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _client.Dispose();
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Starting Registration and Heartbeat Cycle");

        _ = Task.Run(async () =>
        {
            await Register();

            _timer = new PeriodicTimer(TimeSpan.FromSeconds(5));
            while (await _timer.WaitForNextTickAsync(cancellationToken))
            {
                await SendHeartbeat();
            }
        }, cancellationToken);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Ending Heartbeat");
        _timer?.Dispose();
        return Task.CompletedTask;
    }
}
