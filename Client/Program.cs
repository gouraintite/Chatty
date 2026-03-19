namespace Client
{
    class Program
    {
        static void Main(string[] args)
        {
            Client client = new Client("localhost", 12345);
            client.Start();
        }
    }
}   