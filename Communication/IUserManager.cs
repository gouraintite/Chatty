namespace Communication
{
    
    /// Interface for basic user authentication (UserHandler)
    public interface IUserManager
    {
        
        /// Authenticate a user with username and password
        bool AuthenticateUser(string username, string password);

        /// Register an authenticated user with their client ID
        void RegisterUser(string clientId, string username);
        /// Get username by client ID
        
        string? GetUsername(string clientId);

        
        /// Get client ID by username
        string? GetClientId(string username);

        
        /// Remove user when they disconnect
        void RemoveUser(string clientId);
    }
}
