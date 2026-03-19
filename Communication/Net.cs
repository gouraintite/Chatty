using System.Text;
using System.Text.Json;

namespace Communication
{
    /// Network utilities for message serialization/deserialization
    /// Uses length-prefixed framing for reliable message boundaries

    public class Net
    {
        public static void sendMsg(Stream s, Message m)
        {
            // Serialize message to JSON
            string json = JsonSerializer.Serialize(m);
            byte[] messageBytes = Encoding.UTF8.GetBytes(json);

            // Send length prefix (4 bytes)
            byte[] lengthPrefix = BitConverter.GetBytes(messageBytes.Length);
            s.Write(lengthPrefix, 0, 4);

            // Send message
            s.Write(messageBytes, 0, messageBytes.Length);
            s.Flush();
        }

        public static Message rcvMsg(Stream s)
        {
            // Read length prefix (4 bytes)
            byte[] lengthPrefix = new byte[4];
            int bytesRead = 0;
            while (bytesRead < 4)
            {
                int read = s.Read(lengthPrefix, bytesRead, 4 - bytesRead);
                if (read == 0)
                    throw new IOException("Connection closed");
                bytesRead += read;
            }

            int messageLength = BitConverter.ToInt32(lengthPrefix, 0);

            // Read message
            byte[] messageBytes = new byte[messageLength];
            bytesRead = 0;
            while (bytesRead < messageLength)
            {
                int read = s.Read(messageBytes, bytesRead, messageLength - bytesRead);
                if (read == 0)
                    throw new IOException("Connection closed");
                bytesRead += read;
            }

            // Deserialize message
            string json = Encoding.UTF8.GetString(messageBytes);
            return JsonSerializer.Deserialize<Message>(json)!;
        }
    }
}