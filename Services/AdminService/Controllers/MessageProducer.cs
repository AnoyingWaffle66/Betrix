namespace AdminService;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using NetMQ;
using NetMQ.Sockets;

public class MessageProducer : IDisposable
{
    private readonly PushSocket _socket;
    public MessageProducer()
    {
        _socket = new PushSocket();
        _socket.Connect($"tcp://payoutservice:3000");

    }

    public bool SendPayoutData(JsonObject payoutData)
    {

        string message = JsonSerializer.Serialize(payoutData);

        try
        {
            _socket.SendFrame(message);
            return true;
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return false;
        }

    }
    public void Dispose()
    {
        _socket?.Dispose();
    }


}
