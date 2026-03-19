namespace Communication
{
    /// <summary>
    /// Interface for message routing middleware (HandleChatter)
    /// </summary>
    public interface IMessageRouter
    {
        /// <summary>
        /// Route a message to appropriate destination(s)
        /// </summary>
        void RouteMessage(Message message, string clientId);

        /// <summary>
        /// Register a client connection for message routing
        /// </summary>
        void RegisterClient(string clientId, Stream stream);

        /// <summary>
        /// Unregister a client connection
        /// </summary>
        void UnregisterClient(string clientId);

        /// <summary>
        /// Event raised when a message needs to be sent to client(s)
        /// </summary>
        event MessageHandler? OnMessageToSend;
    }

    /// <summary>
    /// Delegate for message handling events
    /// </summary>
    public delegate void MessageHandler(string recipientId, Message message);
}
