using Communication;
using HandleChatter;
using UserHandler;

namespace ChatServer
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Chat Server ===");

            string credentialsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "credentials.json");

            IUserManager userManager = new UserManager(credentialsPath);
            IChatroomManager chatroomManager = new ChatRoomManager();
            IMessageRouter messageRouter = new MessageRouter(userManager, chatroomManager);

            // Case 1: log every message delivery to the console
            messageRouter.OnMessageToSend += (clientId, message) =>
                Console.WriteLine($"[SENT] To {clientId} ({message.Type}): {message.Content}");

            // Case 2: log every chatroom broadcast to the console
            messageRouter.OnChatroomMessage += (roomName, message) =>
                Console.WriteLine($"[ROOM - {roomName}] @{message.Sender}: {message.Content}");

            // Case 3: log every successful authentication to the console
            messageRouter.OnUserAuthenticated += (clientId, username) =>
                Console.WriteLine($"[AUTH] '{username}' authenticated (id: {clientId})");

            int port = 12345;
            Server server = new Server(port, messageRouter, userManager, chatroomManager);

            Console.WriteLine("Press Ctrl+C to stop the server\n");

            Console.CancelKeyPress += (sender, e) =>
            {
                e.Cancel = true;
                Console.WriteLine("\n\nShutting down server...");
                server.Stop();
                Environment.Exit(0);
            };

            server.Start();
        }
    }
}