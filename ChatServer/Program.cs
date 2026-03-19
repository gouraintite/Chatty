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
            IMessageRouter messageRouter = new MessageRouter(userManager);

            int port = 12345;
            Server server = new Server(port, messageRouter, userManager);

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