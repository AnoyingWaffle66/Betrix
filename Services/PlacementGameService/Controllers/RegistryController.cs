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
    private bool _sendingHeartbeat = false;
    private PeriodicTimer? _timer;
    private Task _completedTask = Task.CompletedTask;
    private readonly IConfiguration _config;
    
    private int registerAttmpts = 0;

    public RegistryController(IConfiguration config)
    {
        _config = config;

    }

    public async Task Register()
    {
        Console.WriteLine("Attemping Registration...");

        using StringContent postContent = new(JsonSerializer.Serialize(new { url = _config["SERVICE_URL"], serviceName = _config["SERVICE_NAME"], gameType = "PlacementGame" }), Encoding.UTF8, "application/json");

        HttpResponseMessage callResponse = await _client.PostAsync("http://registryservice:5000/register", postContent);

        if (callResponse.StatusCode == System.Net.HttpStatusCode.Conflict)
        {
            Console.WriteLine("Service name conflict detected! This instance may be misconfigured or duplicated.");
            Console.WriteLine("Shutting down to avoid duplicate registrations.");
            Environment.Exit(1);
        }

        try
        {
            callResponse.EnsureSuccessStatusCode();
            registerAttmpts = 0;
        }
        catch
        {
            _registered = false;
            registerAttmpts++;
            Console.WriteLine("Failed to register");
            if (registerAttmpts >= 10)
            {
                Console.WriteLine("To Many Registration Attmpts: Shutting Down...");
                Environment.Exit(1);
            }
            return;
        }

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

        using StringContent postContent = new(JsonSerializer.Serialize(new { serviceName = _config["SERVICE_NAME"] }), Encoding.UTF8, "application/json");

        HttpResponseMessage callResponse;

        try
        {
            callResponse = await _client.PostAsync("http://registryservice:5000/heartbeat", postContent);

            // This will throw if the status code is not 2xx
            callResponse.EnsureSuccessStatusCode();
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                Console.WriteLine("Error: Received not registered error (404). Attempting to register");
                _registered = false;
                await Register();
                return;
            }

            Console.WriteLine($"Failed to send heartbeat. HTTP error: {ex.StatusCode}");
            _registered = false;
            return;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Unexpected error during heartbeat: {ex.Message}");
            _registered = false;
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
        Console.WriteLine("Starting Registration and Heartbeat Cycle");

        // Start a background task that won't block startup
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
        return _completedTask;
    }
}
