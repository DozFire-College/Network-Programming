using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace WindowsFormsApp15
{
    public class ChatServer
    {
        TcpListener server;
        TcpClient client;
        StreamReader reader;
        StreamWriter writer;
        Thread listen;
        bool work;

        public bool IsConnected { get; private set; }

        public event Action<string> Connected;
        public event Action<string> MessageReceived;
        public event Action Disconnected;

        public void Start(int port)
        {
            server = new TcpListener(IPAddress.Any, port);
            server.Start();
            work = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
        }

        public void Stop()
        {
            work = false;
            CloseClient();
            if (server != null)
                server.Stop();
        }

        void Listener()
        {
            while (work)
            {
                TcpClient c;
                try
                {
                    c = server.AcceptTcpClient();
                }
                catch
                {
                    work = false;
                    return;
                }
                client = c;
                NetworkStream stream = c.GetStream();
                reader = new StreamReader(stream, Encoding.UTF8);
                writer = new StreamWriter(stream, new UTF8Encoding(false));
                writer.AutoFlush = true;
                IsConnected = true;
                if (Connected != null)
                    Connected(((IPEndPoint)c.Client.RemoteEndPoint).Address.ToString());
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
