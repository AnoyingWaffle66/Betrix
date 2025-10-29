namespace AdminService;

using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using NetMQ;
using NetMQ.Sockets;

public class MessageProducer
{
    public bool SendPayoutData(JsonObject payoutData)
    {
        using (var requester = new PushSocket())
        {
            requester.Connect("tcp://payoutservice:3000");

            string payload = JsonSerializer.Serialize(payoutData);
            try
            {
                requester.SendFrame(payload);
                return true;
            }
            catch
            {
                return false;
            }
        }
        
    }

}
