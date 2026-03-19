using Communication;
using System.Text.Json;

namespace UserHandler
{
    public class Credential
    {
        public string username { get; set; } = "";
        public string password { get; set; } = "";
    }

    public class CredentialFile
    {
        public List<Credential> users { get; set; } = new List<Credential>();
    }

    /// <summary>
    /// Basic user authentication from JSON file
    /// </summary>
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
}
