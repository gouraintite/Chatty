namespace Communication
{
    // Interface for message routing middleware (HandleChatter)
    public interface IMessageRouter
    {
        // Route a message to appropriate destination(s)
        void RouteMessage(Message message, string clientId);

        // Register a client connection for message routing
        void RegisterClient(string clientId, Stream stream);

        // Unregister a client connection
        void UnregisterClient(string clientId);

        // Raised every time a message is physically sent to a client
        event MessageHandler? OnMessageToSend;

        // Raised when a message is broadcast to a chatroom
        event ChatroomMessageHandler? OnChatroomMessage;

        // Raised when a user successfully authenticates
        event UserAuthenticatedHandler? OnUserAuthenticated;
    }

    // Raised every time a message is physically delivered to a client
    public delegate void MessageHandler(string recipientId, Message message);

    // Raised when a chatroom message needs to be distributed to its members
    public delegate void ChatroomMessageHandler(string roomName, Message message);

    // Raised when a user successfully authenticates
    public delegate void UserAuthenticatedHandler(string clientId, string username);
}
