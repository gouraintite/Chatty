namespace Communication
{
    // Interface for managing chatrooms and user memberships
    public interface IChatroomManager
    {
        // Create a new chatroom — the creator becomes admin
        bool CreateChatroom(string chatroomName, string adminUsername);

        // Add a user to a chatroom — only the chatroom admin can invite
        bool InviteUser(string chatroomName, string adminUsername, string targetUsername);

        // Remove a user from a chatroom
        bool LeaveChatroom(string chatroomName, string username);

        // Get list of users in a chatroom
        List<string> GetUsersInChatroom(string chatroomName);

        // Get list of all chatrooms
        List<string> GetAllChatrooms();
    }
}