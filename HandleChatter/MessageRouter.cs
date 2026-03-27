using Communication;

namespace HandleChatter
{
    // Message routing middleware - handles chat logic and message distribution

    public class MessageRouter : IMessageRouter
    {
        private readonly Dictionary<string, Stream> _clientStreams;
        private readonly Dictionary<string, string> _currentRecipient; // clientId -> "all", "@username", or "#roomname"
        private readonly IUserManager _userManager;
        private readonly IChatroomManager _chatroomManager;
        private readonly object _lockObject = new object();
        public event MessageHandler? OnMessageToSend;
        public event ChatroomMessageHandler? OnChatroomMessage;
        public event UserAuthenticatedHandler? OnUserAuthenticated;

        public MessageRouter(IUserManager userManager, IChatroomManager chatroomManager)
        {
            _userManager = userManager;
            _chatroomManager = chatroomManager;
            _clientStreams = new Dictionary<string, Stream>();
            _currentRecipient = new Dictionary<string, string>();

            // Wire internal subscribers
            OnChatroomMessage += BroadcastToChatRoomMembers;
            OnUserAuthenticated += (clientId, username) =>
            {
                SendSystemMessage(clientId, $"Welcome, {username}!");
                BroadcastToAll($"{username} has joined the chat", "SYSTEM");
            };
        }

        public void RegisterClient(string clientId, Stream stream)
        {
            lock (_lockObject)
            {
                _clientStreams[clientId] = stream;
                _currentRecipient[clientId] = "all"; // Default: broadcast to all
                Console.WriteLine($"[ROUTER] Client {clientId} registered");
            }
        }

        public void UnregisterClient(string clientId)
        {
            lock (_lockObject)
            {
                if (_clientStreams.ContainsKey(clientId))
                {
                    string? username = _userManager.GetUsername(clientId);
                    _clientStreams.Remove(clientId);
                    _currentRecipient.Remove(clientId);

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

            string? username = _userManager.GetUsername(clientId);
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

                case "/cmsg":
                    if (parts.Length >= 3)
                    {
                        HandleChatroomMessageCommand(clientId, parts[1], parts[2]);
                    }
                    else
                    {
                        SendSystemMessage(clientId, "Usage: /cmsg #chatroomname <message>");
                    }
                    break;

                case "/create":
                    if (parts.Length >= 2)
                    {
                        HandleCreateChatroomCommand(clientId, parts[1]);
                    }
                    else
                    {
                        SendSystemMessage(clientId, "Usage: /create #chatroomname");
                    }
                    break;

                case "/invite":
                    if (parts.Length >= 3)
                    {
                        HandleInviteCommand(clientId, parts[1], parts[2]);
                    }
                    else
                    {
                        SendSystemMessage(clientId, "Usage: /invite @username #chatroomname");
                    }
                    break;

                case "/help":
                    SendHelpMenu(clientId);
                    break;

                case "/close":
                    SendSystemMessage(clientId, "Help menu closed. Type /help anytime.");
                    break;

                default:
                    SendSystemMessage(clientId, $"Unknown command: {command}. Type /help for the list of commands.");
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

            if (_userManager.AuthenticateUser(username, password))
            {
                _userManager.RegisterUser(clientId, username);
                OnUserAuthenticated?.Invoke(clientId, username);
            }
            else
            {
                SendSystemMessage(clientId, "Authentication failed. Invalid username or password.");
            }
        }

        private void HandleMessageCommand(string clientId, string content)
        {
            string recipient = _currentRecipient.GetValueOrDefault(clientId, "all");
            string? senderUsername = _userManager.GetUsername(clientId);

            if (recipient.StartsWith('#'))
            {
                string roomName = recipient[1..];
                var members = _chatroomManager.GetUsersInChatroom(roomName);
                if (!members.Contains(senderUsername!))
                {
                    SendSystemMessage(clientId, $"You are no longer a member of '{roomName}'. Switching back to broadcast.");
                    _currentRecipient[clientId] = "all";
                    return;
                }
                OnChatroomMessage?.Invoke(roomName, new Message(senderUsername!, roomName, content, MessageType.Broadcast) { Chatroom = roomName });
            }
            else if (recipient == "all")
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
            string? senderUsername = _userManager.GetUsername(clientId);

            if (recipient.StartsWith('@'))
                recipient = recipient[1..];

            if (recipient.Equals("all", StringComparison.OrdinalIgnoreCase))
            {
                _currentRecipient[clientId] = "all";
                BroadcastToAll(content, senderUsername!);
            }
            else
            {
                _currentRecipient[clientId] = recipient;
                SendPrivateMessage(clientId, recipient, content);
            }
        }

        private void HandleChatroomMessageCommand(string clientId, string roomTarget, string content)
        {
            string? senderUsername = _userManager.GetUsername(clientId);
            string roomName = roomTarget.StartsWith('#') ? roomTarget[1..] : roomTarget;

            var members = _chatroomManager.GetUsersInChatroom(roomName);
            if (members.Count == 0)
            {
                SendSystemMessage(clientId, $"Chatroom '{roomName}' does not exist.");
                return;
            }
            if (!members.Contains(senderUsername!))
            {
                SendSystemMessage(clientId, $"You are not a member of '{roomName}'.");
                return;
            }

            _currentRecipient[clientId] = $"#{roomName}";
            OnChatroomMessage?.Invoke(roomName, new Message(senderUsername!, roomName, content, MessageType.Broadcast) { Chatroom = roomName });
        }

        private void HandleCreateChatroomCommand(string clientId, string roomTarget)
        {
            string? adminUsername = _userManager.GetUsername(clientId);
            string roomName = roomTarget.StartsWith('#') ? roomTarget[1..] : roomTarget;

            bool created = _chatroomManager.CreateChatroom(roomName, adminUsername!);
            if (created)
                SendSystemMessage(clientId, $"Chatroom '{roomName}' created. You are the admin. Use /invite @username #{roomName} to add members.");
            else
                SendSystemMessage(clientId, $"Chatroom '{roomName}' already exists.");
        }

        private void HandleInviteCommand(string clientId, string targetUser, string roomTarget)
        {
            string? adminUsername = _userManager.GetUsername(clientId);
            string username = targetUser.StartsWith('@') ? targetUser[1..] : targetUser;
            string roomName = roomTarget.StartsWith('#') ? roomTarget[1..] : roomTarget;

            string? targetClientId = _userManager.GetClientId(username);
            if (targetClientId == null)
            {
                SendSystemMessage(clientId, $"User '{username}' not found or offline.");
                return;
            }

            bool success = _chatroomManager.InviteUser(roomName, adminUsername!, username);
            if (success)
            {
                SendSystemMessage(clientId, $"'{username}' has been invited to '{roomName}'.");
                SendSystemMessage(targetClientId, $"You have been invited to chatroom '{roomName}' by {adminUsername}. Use /cmsg #{roomName} <message> to chat.");
            }
            else
            {
                SendSystemMessage(clientId, $"Could not invite '{username}' to '{roomName}'. You may not be the admin, the room may not exist, or the user is already a member.");
            }
        }

        private void SendHelpMenu(string clientId)
        {
            string helpText =
                "\n=== Chatty Help Menu ===\n" +
                "\n  MESSAGING\n" +
                "  /msg <message>                       Send to everyone (or current recipient)\n" +
                "  /pmsg @username <message>            Send a private message — sets current recipient\n" +
                "  /pmsg @all <message>                 Broadcast to everyone — resets current recipient\n" +
                "  /cmsg #chatroomname <message>        Send to a chatroom — sets current recipient\n" +
                "\n  CHATROOMS\n" +
                "  /create #chatroomname                Create a new chatroom (you become the admin)\n" +
                "  /invite @username #chatroomname      Invite a user to a chatroom  [admin only]\n" +
                "\n  GENERAL\n" +
                "  /help                                Show this help menu\n" +
                "  /close                               Close this help menu\n" +
                "  /quit  or  /stop                     Disconnect from the server\n" +
                "========================\n";

            SendSystemMessage(clientId, helpText);
        }

        private void SendPrivateMessage(string senderId, string recipientUsername, string content)
        {
            string? senderUsername = _userManager.GetUsername(senderId);
            string? recipientClientId = _userManager.GetClientId(recipientUsername);

            if (recipientClientId != null && _clientStreams.ContainsKey(recipientClientId))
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

            lock (_lockObject)
            {
                foreach (var clientId in _clientStreams.Keys)
                {
                    if (_userManager.GetUsername(clientId) != null)
                    {
                        SendMessageToClient(clientId, broadcastMsg);
                    }
                }
            }

            Console.WriteLine($"[ROUTER] Broadcast from {sender}: {content}");
        }
 
        private void BroadcastToChatRoomMembers(string roomName, Message message)
        {
            var roomUsernames = _chatroomManager.GetUsersInChatroom(roomName);

            lock (_lockObject)
            {
                foreach (var username in roomUsernames)
                {
                    string? clientId = _userManager.GetClientId(username);
                    if (clientId != null && _clientStreams.ContainsKey(clientId))
                        SendMessageToClient(clientId, message);
                }
            }
        }

        private void HandleQuitCommand(string clientId)
        {
            string? username = _userManager.GetUsername(clientId);
            SendSystemMessage(clientId, "Goodbye!");
            Console.WriteLine($"[ROUTER] {username} requested to quit");
        }

        private void SendMessageToClient(string clientId, Message message)
        {
            if (_clientStreams.TryGetValue(clientId, out Stream? stream))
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
