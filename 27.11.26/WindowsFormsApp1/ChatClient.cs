using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WindowsFormsApp1
{
    public class ChatClient
    {
        TcpClient client;
        StreamReader reader;
        StreamWriter writer;
        Thread listen;

        public bool IsConnected { get; private set; }

        public event Action<string> MessageReceived;
        public event Action Disconnected;

        public void Connect(string host, int port)
        {
            client = new TcpClient();
            try
            {
                client.Connect(host, port);
            }
            catch
            {
                client.Close();
                throw;
            }
            NetworkStream stream = client.GetStream();
            reader = new StreamReader(stream, Encoding.UTF8);
            writer = new StreamWriter(stream, new UTF8Encoding(false));
            writer.AutoFlush = true;
            IsConnected = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
        }

        public void Disconnect()
        {
            CloseClient();
        }

        void Listener()
        {
            try
            {
                while (true)
                {
                    string text = reader.ReadLine();
                    if (text == null)
                        break;
                    if (MessageReceived != null)
                        MessageReceived(text);
                    if (IsBye(text))
                        break;
                }
            }
            catch
            {
            }
            CloseClient();
            if (Disconnected != null)
                Disconnected();
        }

        public void Send(string text)
        {
            if (!IsConnected)
                return;
            try
            {
                writer.WriteLine(text);
            }
            catch
            {
            }
            if (IsBye(text))
                CloseClient();
        }

        void CloseClient()
        {
            IsConnected = false;
            if (client == null)
                return;
            try
            {
                client.Client.Shutdown(SocketShutdown.Both);
            }
            catch
            {
            }
            client.Close();
        }

        public static bool IsBye(string text)
        {
            return text.Trim().ToLower() == "bye";
        }
    }
}
