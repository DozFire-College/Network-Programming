using System;
using System.Net;
using System.Net.Sockets;

namespace WindowsFormsApp1
{
    public class HelloClient
    {
        public string ServerIp { get; private set; }

        public string Send(string host, int port, string text)
        {
            Socket soc = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                soc.Connect(host, port);
                soc.ReceiveTimeout = 5000;
                ServerIp = ((IPEndPoint)soc.RemoteEndPoint).Address.ToString();
                Helper.Send(soc, text);
                soc.Shutdown(SocketShutdown.Send);
                return Helper.Receive(soc);
            }
            finally
            {
                soc.Close();
            }
        }
    }
}
