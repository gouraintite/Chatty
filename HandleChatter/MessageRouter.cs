using Communication;

namespace HandleChatter
{
    // Message routing middleware - handles chat logic and message distribution

    public class MessageRouter : IMessageRouter
    {
        private readonly Dictionary<string, Stream> clientStreams;
        private readonly Dictionary<string, string> currentRecipient; // clientId -> recipient (username or "all")
        private readonly IUserManager userManager;
        private readonly object lockObject = new object();

        public event MessageHandler? OnMessageToSend;

        public MessageRouter(IUserManager userManager)
        {
            this.userManager = userManager;
            clientStreams = new Dictionary<string, Stream>();
            currentRecipient = new Dictionary<string, string>();
        }

        public void RegisterClient(string clientId, Stream stream)
        {
            lock (lockObject)
            {
                clientStreams[clientId] = stream;
                currentRecipient[clientId] = "all"; // Default: broadcast to all
                Console.WriteLine($"[ROUTER] Client {clientId} registered");
            }
        }

        public void UnregisterClient(string clientId)
        {
            lock (lockObject)
            {
                if (clientStreams.ContainsKey(clientId))
                {
                    string? username = userManager.GetUsername(clientId);
                    clientStreams.Remove(clientId);
                    currentRecipient.Remove(clientId);

                    if (username != null)
                    {
                        BroadcastToAll($"{username} has left the chat", "SYSTEM");
                    }

                    Console.WriteLine($"[ROUTER] Client {clientId} unregistered");
                }
            }
        }

        public void RouteMessage(Message message, string clientId)
        {
            if (message.Type == MessageType.Authentication)
            {
                HandleAuthentication(message, clientId);
                return;
            }

            string? username = userManager.GetUsername(clientId);
            if (username == null)
            {
                SendSystemMessage(clientId, "Please authenticate first");
                return;
            }

            message.Sender = username;

            if (message.Content.StartsWith("/"))
            {
                HandleCommand(message, clientId);
                return;
            }

            SendSystemMessage(clientId, "Use /msg <message> to send to everyone, or /pmsg @user <message> for private messages");
        }

        private void HandleCommand(Message message, string clientId)
        {
            string[] parts = message.Content.Split(' ', 3);
            string command = parts[0].ToLower();

            switch (command)
            {
                case "/quit":
                case "/stop":
                    HandleQuitCommand(clientId);
                    break;

                case "/msg":
                    if (parts.Length >= 2)
                    {
                        string msgContent = message.Content.Substring(5); // Remove "/msg "
                        HandleMessageCommand(clientId, msgContent);
                    }
                    else
                    {
                        SendSystemMessage(clientId, "Usage: /msg <message>");
                    }
                    break;

                case "/pmsg":
                    if (parts.Length >= 3)
                    {
                        string recipient = parts[1];
                        string msgContent = parts[2];
                        HandlePrivateMessageCommand(clientId, recipient, msgContent);
                    }
                    else
                    {
                        SendSystemMessage(clientId, "Usage: /pmsg @username <message> or /pmsg @all <message>");
                    }
                    break;

                default:
                    SendSystemMessage(clientId, $"Unknown command: {command}. Use /msg or /pmsg");
                    break;
            }
        }

        private void HandleAuthentication(Message message, string clientId)
        {
            string[] parts = message.Content.Split(':');
            if (parts.Length != 2)
            {
                SendSystemMessage(clientId, "Invalid credentials format");
                return;
            }

            string username = parts[0];
            string password = parts[1];

            if (userManager.AuthenticateUser(username, password))
            {
                userManager.RegisterUser(clientId, username);
                SendSystemMessage(clientId, $"Welcome, {username}!");
                BroadcastToAll($"{username} has joined the chat", "SYSTEM");
                Console.WriteLine($"[ROUTER] {username} authenticated successfully");
            }
            else
            {
                SendSystemMessage(clientId, "Authentication failed. Invalid username or password.");
            }
        }

        private void HandleMessageCommand(string clientId, string content)
        {
            string recipient = currentRecipient.GetValueOrDefault(clientId, "all");
            string? senderUsername = userManager.GetUsername(clientId);

            if (recipient == "all")
            {
                BroadcastToAll(content, senderUsername!);
            }
            else
            {
                SendPrivateMessage(clientId, recipient, content);
            }
        }

        private void HandlePrivateMessageCommand(string clientId, string recipient, string content)
        {
            string? senderUsername = userManager.GetUsername(clientId);

            if (recipient.StartsWith("@"))
            {
                recipient = recipient.Substring(1);
            }

            if (recipient.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                currentRecipient[clientId] = "all";
                BroadcastToAll(content, senderUsername!);
            }
            else
            {
                currentRecipient[clientId] = recipient;
                SendPrivateMessage(clientId, recipient, content);
            }
        }

        private void SendPrivateMessage(string senderId, string recipientUsername, string content)
        {
            string? senderUsername = userManager.GetUsername(senderId);
            string? recipientClientId = userManager.GetClientId(recipientUsername);

            if (recipientClientId != null && clientStreams.ContainsKey(recipientClientId))
            {
                Message privateMsg = new Message(senderUsername!, recipientUsername, content, MessageType.Private);
                SendMessageToClient(recipientClientId, privateMsg);

                // Message confirmMsg = new Message(senderUsername!, recipientUsername, content, MessageType.Private);
                // SendMessageToClient(senderId, confirmMsg);

                Console.WriteLine($"[ROUTER] Private: {senderUsername} -> {recipientUsername}: {content}");
            }
            else
            {
                SendSystemMessage(senderId, $"User '{recipientUsername}' not found or offline");
            }
        }

        private void BroadcastToAll(string content, string sender)
        {
            Message broadcastMsg = new Message(sender, "All", content, MessageType.Broadcast);

            lock (lockObject)
            {
                foreach (var clientId in clientStreams.Keys)
                {
                    if (userManager.GetUsername(clientId) != null)
                    {
                        SendMessageToClient(clientId, broadcastMsg);
                    }
                }
            }

            Console.WriteLine($"[ROUTER] Broadcast from {sender}: {content}");
        }

        private void HandleQuitCommand(string clientId)
        {
            string? username = userManager.GetUsername(clientId);
            SendSystemMessage(clientId, "Goodbye!");
            Console.WriteLine($"[ROUTER] {username} requested to quit");
        }

        private void SendMessageToClient(string clientId, Message message)
        {
            if (clientStreams.TryGetValue(clientId, out Stream? stream))
            {
                try
                {
                    Net.sendMsg(stream, message);
                    OnMessageToSend?.Invoke(clientId, message);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[ROUTER] Error sending to {clientId}: {ex.Message}");
                }
            }
        }

        private void SendSystemMessage(string clientId, string content)
        {
            Message sysMsg = new Message("SYSTEM", clientId, content, MessageType.System);
            SendMessageToClient(clientId, sysMsg);
        }
    }
}
