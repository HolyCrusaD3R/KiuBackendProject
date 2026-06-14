using BackendProject.Models;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BackendProject.Services
{
    public class ChatSessionService
    {
        // --- INITIATOR LOGIC ---
        public async Task HostSessionAsync(DiscoveryPayload request)
        {
            var listener = new TcpListener(IPAddress.Any, request.TcpPort);
            listener.Start();
            Console.WriteLine($"Listening for TCP connection on port {request.TcpPort}...");

            using var client = await listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            await using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            // 1. Wait for Handshake
            var handshakeMsg = await reader.ReadLineAsync();
            if (handshakeMsg == $"{ProtocolConstants.Handshake}|{request.Uuid}")
            {
                // Verify deadline
                if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() <= request.Deadline)
                {
                    await writer.WriteLineAsync($"{ProtocolConstants.Response}|{ProtocolConstants.Accept}");
                    Console.WriteLine("Handshake successful. You are connected!");
                    await RunSimplexChatLoopAsync(reader, writer, isMyTurnToStart: true);
                }
                else
                {
                    await writer.WriteLineAsync($"{ProtocolConstants.Response}|{ProtocolConstants.Reject}");
                    Console.WriteLine("Connection rejected: Deadline expired.");
                }
            }
            else
            {
                await writer.WriteLineAsync($"{ProtocolConstants.Response}|{ProtocolConstants.Reject}");
                Console.WriteLine("Connection rejected: Invalid UUID.");
            }
        }

        // --- RECIPIENT LOGIC ---
        public async Task JoinSessionAsync(DiscoveryPayload request)
        {
            using var client = new TcpClient();
            await client.ConnectAsync(request.InitiatorIp, request.TcpPort);

            await using var stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            await using var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            // 1. Send Handshake
            await writer.WriteLineAsync($"{ProtocolConstants.Handshake}|{request.Uuid}");

            // 2. Wait for Response
            var response = await reader.ReadLineAsync();
            if (response == $"{ProtocolConstants.Response}|{ProtocolConstants.Accept}")
            {
                Console.WriteLine("Handshake successful. You are connected!");
                await RunSimplexChatLoopAsync(reader, writer, isMyTurnToStart: false);
            }
            else
            {
                Console.WriteLine("Connection rejected by initiator.");
            }
        }

        // --- CHAT LOOP (SIMPLEX) ---
        private async Task RunSimplexChatLoopAsync(StreamReader reader, StreamWriter writer, bool isMyTurnToStart)
        {
            bool isMyTurn = isMyTurnToStart;

            while (true)
            {
                if (isMyTurn)
                {
                    Console.Write("You: ");
                    var msg = Console.ReadLine() ?? string.Empty;

                    if (msg.Equals("exit", StringComparison.CurrentCultureIgnoreCase))
                    {
                        await writer.WriteLineAsync(ProtocolConstants.Close);
                        break;
                    }

                    var byteLen = Encoding.UTF8.GetByteCount(msg);
                    await writer.WriteLineAsync($"{ProtocolConstants.Msg}|{byteLen}|{msg}");

                    // Wait for ACK
                    var ack = await reader.ReadLineAsync();
                    if (ack != ProtocolConstants.Ack)
                    {
                        Console.WriteLine("Protocol Error: Did not receive ACK.");
                        break;
                    }
                    isMyTurn = false; // Turn passes to the other user
                }
                else
                {
                    Console.WriteLine("Waiting for message...");
                    var incoming = await reader.ReadLineAsync();

                    if (string.IsNullOrEmpty(incoming) || incoming == ProtocolConstants.Close)
                    {
                        Console.WriteLine("Connection closed by peer.");
                        await writer.WriteLineAsync(ProtocolConstants.Ack); // Final ack
                        break;
                    }

                    if (incoming.StartsWith(ProtocolConstants.Msg))
                    {
                        var parts = incoming.Split('|', 3);
                        if (parts.Length == 3)
                        {
                            Console.WriteLine($"Peer: {parts[2]}");
                            await writer.WriteLineAsync(ProtocolConstants.Ack);
                            isMyTurn = true; // Turn passes back to you
                        }
                    }
                }
            }
        }
    }
}
