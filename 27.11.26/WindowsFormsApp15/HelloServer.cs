using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace WindowsFormsApp15
{
    public class HelloServer
    {
        Socket listener;
        Thread listen;
        bool work;

        public string Answer { get; set; }

        public event Action<string, string> Received;

        public HelloServer()
        {
            Answer = "Привет, клиент!";
        }

        public void Start(int port)
        {
            listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            listener.Bind(new IPEndPoint(IPAddress.Any, port));
            listener.Listen(10);
            work = true;
            listen = new Thread(new ThreadStart(Listener));
            listen.IsBackground = true;
            listen.Start();
        }

        public void Stop()
        {
            work = false;
            if (listener != null)
                listener.Close();
        }

        void Listener()
        {
            while (work)
            {
                Socket soc;
                try
                {
                    soc = listener.Accept();
                }
                catch
                {
                    work = false;
                    return;
                }
                try
                {
                    soc.ReceiveTimeout = 5000;
                    string ip = ((IPEndPoint)soc.RemoteEndPoint).Address.ToString();
                    string text = Helper.Receive(soc);
                    if (Received != null)
                        Received(ip, text);
                    Helper.Send(soc, Answer);
                    soc.Shutdown(SocketShutdown.Both);
                }
                catch (SocketException)
                {
                }
                finally
                {
                    soc.Close();
                }
            }
        }
    }
}
