using BackendProject.Models;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BackendProject.Services
{
    public class DiscoveryService
    {
        public async Task BroadcastRequestAsync(DiscoveryPayload payload)
        {
            using var udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;

            var endpoint = new IPEndPoint(IPAddress.Broadcast, ProtocolConstants.BroadcastPort);
            var bytes = Encoding.UTF8.GetBytes(payload.ToString());

            Console.WriteLine("Broadcasting discovery message...");
            await udpClient.SendAsync(bytes, bytes.Length, endpoint);
        }

        public async Task<DiscoveryPayload?> ListenForDiscoveryAsync(string myNickname)
        {
            using var udpClient = new UdpClient(ProtocolConstants.BroadcastPort);
            Console.WriteLine($"Listening for connection requests for '{myNickname}'...");

            while (true)
            {
                var result = await udpClient.ReceiveAsync();
                var message = Encoding.UTF8.GetString(result.Buffer);

                var payload = DiscoveryPayload.Parse(message, result.RemoteEndPoint.Address.ToString());

                if (payload != null && payload.Nickname.Equals(myNickname, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"\nReceived connection request from {payload.InitiatorIp}");
                    return payload;
                }
            }
        }
    }
}
