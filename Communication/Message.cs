namespace Communication
{
    /// <summary>
    /// Message types for routing
    /// </summary>
    public enum MessageType
    {
        Broadcast,      // Message to all users in chatroom
        Private,        // Private message to specific user
        System,         // System notification
        Authentication  // Authentication/login message
    }

    public class Message
    {
        public string Sender { get; set; }
        public string Recipient { get; set; }
        public string Content { get; set; }
        public DateTime Timestamp { get; set; }
        public MessageType Type { get; set; }
        public string? Chatroom { get; set; }

        public Message(string sender, string recipient, string content, MessageType type = MessageType.Broadcast)
        {
            Sender = sender;
            Recipient = recipient;
            Content = content;
            Timestamp = DateTime.Now;
            Type = type;
        }

        public override string ToString()
        {
            return Type switch
            {
                MessageType.Private => $"[{Timestamp:HH:mm:ss}] [PM] {Sender} -> {Recipient}: {Content}",
                MessageType.System => $"[{Timestamp:HH:mm:ss}] [SYSTEM]: {Content}",
                MessageType.Authentication => $"[AUTH] {Sender}: {Content}",
                _ => $"[{Timestamp:HH:mm:ss}] {Sender}: {Content}"
            };
        }
    }
}