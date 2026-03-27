using System.Net;
using System.Net.Sockets;
using Communication;

namespace ChatServer
{
    // TCP Server - handles network connections only
    // Delegates message processing to middleware layer (HandleChatter)
    public class Server
    {
        private readonly int port;
        private TcpListener? listener;
        private bool isRunning;
        private readonly IMessageRouter messageRouter;
        private readonly IUserManager userManager;
        private readonly IChatroomManager chatroomManager;

        public Server(int port, IMessageRouter messageRouter, IUserManager userManager, IChatroomManager chatroomManager)
        {
            this.port = port;
            this.messageRouter = messageRouter;
            this.userManager = userManager;
            this.chatroomManager = chatroomManager;
            isRunning = false;
        }

        public void Start()
        {
            listener = new TcpListener(IPAddress.Loopback, port); // The loopback address is equivalent to 127.0.0.1 in dotted-decimal notation.
            listener.Start();
            isRunning = true;

            Console.WriteLine($"[SERVER] Started on port {port}");
            Console.WriteLine("[SERVER] Waiting for connections...");

            while (isRunning)
            {
                try
                {
                    TcpClient client = listener.AcceptTcpClient();
                    Console.WriteLine($"[SERVER] New connection from {client.Client.RemoteEndPoint}");

                    Thread clientThread = new Thread(() => HandleClient(client));
                    clientThread.Start();
                }
                catch (SocketException)
                {
                    if (!isRunning)
                        break;
                }
            }
        }

        public void Stop()
        {
            isRunning = false;
            listener?.Stop();
            Console.WriteLine("[SERVER] Stopped");
        }

        private void HandleClient(TcpClient client)
        {
            string clientId = Guid.NewGuid().ToString();
            Stream stream = client.GetStream();

            try
            {
                messageRouter.RegisterClient(clientId, stream);

                while (isRunning && client.Connected)
                {
                    try
                    {
                        Message message = Net.rcvMsg(stream);
                        Console.WriteLine($"[SERVER] Received from {clientId}: {message.Content}");
                        messageRouter.RouteMessage(message, clientId);
                    }
                    catch (IOException)
                    {
                        Console.WriteLine($"[SERVER] Client {clientId} disconnected (IO error)");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"[SERVER] Error processing message from {clientId}: {ex.Message}");
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SERVER] Client {clientId} handler error: {ex.Message}");
            }
            finally
            {
                messageRouter.UnregisterClient(clientId);
                userManager.RemoveUser(clientId);
                client.Close();
                Console.WriteLine($"[SERVER] Client {clientId} disconnected");
            }
        }
    }
}