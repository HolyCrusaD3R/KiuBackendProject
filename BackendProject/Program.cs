using BackendProject.Models;
using BackendProject.Services;

namespace BackendProject
{
    internal static class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Local Network Chat Protocol (LNCP) ===");
            Console.WriteLine("Choose role: \n1. Initiator (Start Chat) \n2. Recipient (Wait for Chat)");
            var choice = Console.ReadLine();

            var discoveryService = new DiscoveryService();
            var chatService = new ChatSessionService();

            if (choice == "1")
            {
                Console.Write("Enter recipient's nickname: ");
                var nickname = Console.ReadLine() ?? "Peer";

                var request = new DiscoveryPayload
                {
                    Nickname = nickname,
                    Deadline = DateTimeOffset.UtcNow.AddMinutes(2).ToUnixTimeSeconds(),
                    TcpPort = 8080, // In a real scenario, find a free dynamic port
                    Uuid = Guid.NewGuid().ToString()
                };

                // Start listening on TCP in the background
                var hostTask = chatService.HostSessionAsync(request);

                // Broadcast UDP
                await discoveryService.BroadcastRequestAsync(request);

                // Wait for the connection and chat to finish
                await hostTask;
            }
            else if (choice == "2")
            {
                Console.Write("Enter your nickname to listen for: ");
                var nickname = Console.ReadLine() ?? "Peer";

                // Wait for a valid UDP broadcast
                var request = await discoveryService.ListenForDiscoveryAsync(nickname);

                if (request != null)
                {
                    Console.Write("Accept connection? (y/n): ");
                    if (Console.ReadLine()?.ToLower() == "y")
                    {
                        await chatService.JoinSessionAsync(request);
                    }
                }
            }

            Console.WriteLine("Application exiting.");
        }
    }
}
