using System.Net.Sockets;
using Communication;

namespace Client
{
    // Chat client - handles connection and messaging
    public class Client
    {
        private readonly string hostname;
        private readonly int port;
        private TcpClient? tcpClient;
        private Stream? stream;
        private string? username;
        private bool isRunning;

        public Client(string hostname, int port)
        {
            this.hostname = hostname;
            this.port = port;
            this.isRunning = false;
        }

        public void Start()
        {
            try
            {
                Console.WriteLine("=== Chat Client ===\n");

                tcpClient = new TcpClient(hostname, port);
                stream = tcpClient.GetStream();
                isRunning = true;

                Console.WriteLine($"Connected to server at {hostname}:{port}\n");

                // Start receiver thread before authentication
                Thread receiverThread = new Thread(ReceiveMessages);
                receiverThread.Start();

                if (!Authenticate())
                {
                    Console.WriteLine("\nAuthentication failed. Exiting...");
                    Stop();
                    return;
                }

                SendMessages();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Connection failed: {ex.Message}");
            }
        }

        private bool Authenticate()
        {
            Console.Write("Username: ");
            username = Console.ReadLine();

            while (string.IsNullOrWhiteSpace(username))
            {
                Console.Write("Please enter a valid username: ");
                username = Console.ReadLine();
            }

            Console.Write("Password: ");
            string? password = ReadPassword();
            Console.WriteLine(); 

            string credentials = $"{username}:{password}";
            Message authMsg = new Message(username, "Server", credentials, MessageType.Authentication);

            try
            {
                Net.sendMsg(stream!, authMsg);

                // Give a moment for server to process
                Thread.Sleep(500);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Authentication error: {ex.Message}");
                return false;
            }
        }

        private string ReadPassword()
        {
            string password = "";
            ConsoleKeyInfo key;

            do
            {
                key = Console.ReadKey(true);

                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    password += key.KeyChar;
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password = password.Substring(0, password.Length - 1);
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);

            Console.WriteLine();
            return password;
        }

        private void SendMessages()
        {
            // Wait a bit for authentication messages to be displayed
            Thread.Sleep(800);

            Console.WriteLine("\n=== Commands ===");
            Console.WriteLine("/msg <message>                     - Send to everyone (or current recipient)");
            Console.WriteLine("/pmsg @username <message>          - Send a private message");
            Console.WriteLine("/pmsg @all <message>               - Broadcast to everyone");
            Console.WriteLine("/cmsg #chatroomname <message>      - Send to a chatroom");
            Console.WriteLine("/create #chatroomname              - Create a chatroom (you become admin)");
            Console.WriteLine("/invite @username #chatroomname    - Invite a user to a chatroom (admin only)");
            Console.WriteLine("/help                              - Show full help on server");
            Console.WriteLine("/quit or /stop                     - Exit");
            Console.WriteLine("================\n");

            while (isRunning)
            {
                try
                {
                    string? input = Console.ReadLine();

                    if (string.IsNullOrWhiteSpace(input))
                        continue;

                    if (input == "/quit" || input == "/stop")
                    {
                        Message quitMsg = new Message(username!, "Server", "/quit");
                        Net.sendMsg(stream!, quitMsg);
                        Stop();
                        break;
                    }

                    Message message = new Message(username!, "Server", input);
                    Net.sendMsg(stream!, message);
                }
                catch (Exception ex)
                {
                    if (isRunning)
                    {
                        Console.WriteLine($"\n[ERROR] Failed to send message: {ex.Message}");
                    }
                    break;
                }
            }
        }

        private void ReceiveMessages()
        {
            try
            {
                while (isRunning && tcpClient != null && tcpClient.Connected)
                {
                    try
                    {
                        Message message = Net.rcvMsg(stream!);
                        DisplayMessage(message);
                    }
                    catch (IOException)
                    {
                        if (isRunning)
                        {
                            Console.WriteLine("\n[ERROR] Connection to server lost");
                            Stop();
                        }
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"\n[ERROR] Failed to receive message: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                if (isRunning)
                {
                    Console.WriteLine($"\n[ERROR] Receiver thread error: {ex.Message}");
                    Stop();
                }
            }
        }

        private void DisplayMessage(Message message)
        {
            Console.WriteLine(message);
        }

        private void Stop()
        {
            isRunning = false;
            stream?.Close();
            tcpClient?.Close();
            Console.WriteLine("\nDisconnected from server. Goodbye!");
        }
    }
}
