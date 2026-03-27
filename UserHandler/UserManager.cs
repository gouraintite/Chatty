using System.Text.Json;
using Communication;

namespace UserHandler
{
    public class Credential
    {
        public string username { get; set; } = "";
        public string password { get; set; } = "";
    }

    public class ChatRoom
    {
        public string Name { get; set; } = "";
        public string AdminUsername { get; set; } = "";
        private DateTime creationdate = new DateTime();
        public List<string> Participants { get; set; } = new List<string>();

        public ChatRoom(string name, string adminUsername)
        {
            Name = name;
            AdminUsername = adminUsername;
            creationdate = DateTime.Now;
            Participants.Add(adminUsername);
        }

        public bool AddParticipant(string username)
        {
            if (Participants.Contains(username))
                return false;
            Participants.Add(username);
            return true;
        }

        public bool RemoveParticipant(string username)
        {
            return Participants.Remove(username);
        }
    }

    public class CredentialFile
    {
        public List<Credential> users { get; set; } = new List<Credential>();
    }

    /// Basic user authentication from JSON file
    public class UserManager : IUserManager
    {
        private readonly Dictionary<string, string> clientIdToUsername;
        private readonly Dictionary<string, string> usernameToClientId;
        private readonly List<Credential> validCredentials;
        private readonly object lockObject = new object();

        public UserManager(string credentialsPath)
        {
            clientIdToUsername = new Dictionary<string, string>();
            usernameToClientId = new Dictionary<string, string>();
            validCredentials = LoadCredentials(credentialsPath);
        }

        private List<Credential> LoadCredentials(string path)
        {
            try
            {
                string json = File.ReadAllText(path);
                var credFile = JsonSerializer.Deserialize<CredentialFile>(json);
                Console.WriteLine($"[USER_MGR] Loaded {credFile?.users.Count ?? 0} valid credentials");
                return credFile?.users ?? new List<Credential>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[USER_MGR] Error loading credentials: {ex.Message}");
                return new List<Credential>();
            }
        }

        public bool AuthenticateUser(string username, string password)
        {
            return validCredentials.Any(c =>
                c.username.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                c.password == password);
        }

        public void RegisterUser(string clientId, string username)
        {
            lock (lockObject)
            {
                clientIdToUsername[clientId] = username;
                usernameToClientId[username.ToLower()] = clientId;
                Console.WriteLine($"[USER_MGR] User '{username}' registered with ID: {clientId}");
            }
        }

        public string? GetUsername(string clientId)
        {
            lock (lockObject)
            {
                return clientIdToUsername.GetValueOrDefault(clientId);
            }
        }

        public string? GetClientId(string username)
        {
            lock (lockObject)
            {
                return usernameToClientId.GetValueOrDefault(username.ToLower());
            }
        }

        public void RemoveUser(string clientId)
        {
            lock (lockObject)
            {
                if (clientIdToUsername.TryGetValue(clientId, out string? username))
                {
                    clientIdToUsername.Remove(clientId);
                    usernameToClientId.Remove(username.ToLower());
                    Console.WriteLine($"[USER_MGR] User '{username}' removed");
                }
            }
        }
    }

    public class ChatRoomManager : IChatroomManager
    {
        private readonly Dictionary<string, ChatRoom> chatRooms;
        private readonly object lockObject = new object();

        public ChatRoomManager()
        {
            chatRooms = new Dictionary<string, ChatRoom>();
        }

        public bool CreateChatroom(string chatroomName, string adminUsername)
        {
            lock (lockObject)
            {
                if (chatRooms.ContainsKey(chatroomName))
                {
                    Console.WriteLine($"[CHAT_ROOM_MGR] Chatroom '{chatroomName}' already exists");
                    return false;
                }
                chatRooms[chatroomName] = new ChatRoom(chatroomName, adminUsername);
                Console.WriteLine($"[CHAT_ROOM_MGR] Chatroom '{chatroomName}' created by '{adminUsername}'");
                return true;
            }
        }

        // Only the chatroom admin can invite participants
        public bool InviteUser(string chatroomName, string adminUsername, string targetUsername)
        {
            lock (lockObject)
            {
                if (!chatRooms.TryGetValue(chatroomName, out ChatRoom? room))
                {
                    Console.WriteLine($"[CHAT_ROOM_MGR] Chatroom '{chatroomName}' not found");
                    return false;
                }

                if (!room.AdminUsername.Equals(adminUsername, StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"[CHAT_ROOM_MGR] '{adminUsername}' is not the admin of '{chatroomName}'");
                    return false;
                }

                bool added = room.AddParticipant(targetUsername);
                if (added)
                    Console.WriteLine($"[CHAT_ROOM_MGR] '{targetUsername}' invited to '{chatroomName}' by '{adminUsername}'");
                else
                    Console.WriteLine($"[CHAT_ROOM_MGR] '{targetUsername}' is already in '{chatroomName}'");
                return added;
            }
        }

        public bool LeaveChatroom(string chatroomName, string username)
        {
            lock (lockObject)
            {
                if (chatRooms.TryGetValue(chatroomName, out ChatRoom? room))
                {
                    return room.RemoveParticipant(username);
                }
                Console.WriteLine($"[SERVER] Chatroom '{chatroomName}' not found for user '{username}' to leave");
                return false;
            }
        }

        public List<string> GetUsersInChatroom(string chatroomName)
        {
            lock (lockObject)
            {
                if (chatRooms.TryGetValue(chatroomName, out ChatRoom? room))
                {
                    return room.Participants.ToList();
                }
                Console.WriteLine($"[CHAT_ROOM_MGR] Chatroom '{chatroomName}' not found to get users");
                return new List<string>();
            }
        }

        public List<string> GetAllChatrooms()
        {
            lock (lockObject)
            {
                return chatRooms.Keys.ToList();
            }
        }

    }
}
